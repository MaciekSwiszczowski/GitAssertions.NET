using System.Globalization;

using LibGit2Sharp;

namespace GitAssertions;

/// <summary>
/// The NoTrackedIgnoredFiles check: fails for every file in the index that an ignore rule matches, which
/// <c>git ls-files -i -c --exclude-standard</c> lists. A rule hides only files Git does not track, so a file committed
/// before its rule, or forced in with <c>git add -f</c>, stays tracked and is reported.
/// <list type="bullet">
/// <item>libgit2 reads the same rule sources as that command: the repository's <c>.gitignore</c> files,
/// <c>.git/info/exclude</c>, and the file <c>core.excludesFile</c> names. It answers by the rules alone, whether or not
/// the file is tracked.</item>
/// <item>A file a <c>!</c> rule brings back is not ignored, so it is not reported. Where libgit2 reads <c>!</c> rules
/// differently from Git, the check makes up for it (<see cref="DroppedIgnoreRules"/>,
/// <see cref="IgnoredFolders"/>).</item>
/// <item>A folder that is itself ignored, such as <c>bin/</c>, is one entry, with its file count, and the fix command
/// removes the folder recursively. That never untracks a file the message did not count, because every tracked file in
/// an ignored folder is reported.</item>
/// <item>With <c>bin/*</c> and <c>!bin/keep.txt</c> the folder is not ignored, only what is inside it, so its files are
/// entries of their own.</item>
/// </list>
/// </summary>
internal static class NoTrackedIgnoredFilesCheck
{
    private const string Rule = "NoTrackedIgnoredFiles";

    private static readonly IReadOnlyList<FixStep> Fixes =
    [
        FixStep.WithPaths("Fix (the files stay on disk), then commit:", "git rm -r --cached"),
    ];

    public static CheckResult Run(Repository repository, string repoPath)
    {
        IndexEntry[] entries = [.. repository.Index];
        string[] trackedPaths = [.. entries.Select(static entry => entry.Path)];

        // A file the walk finds is not ignored. That leaves the ignored files, and those the walk has no answer about,
        // such as one deleted from disk or left out by a sparse checkout. A conflicted file has up to three index
        // entries under one path.
        var visible = WorkingTreeWalk.FindVisible(repository, repoPath, trackedPaths)
            .ToHashSet(GitPathComparer.For(repository));
        string[] ignored =
        [
            .. entries.Where(entry => !visible.Contains(WorkingTreeWalk.PathOnDisk(entry)))
                .Select(static entry => entry.Path)
                .Distinct(StringComparer.Ordinal)
                .Where(new IgnoredFolders(repository).IsIgnored),
        ];
        if (ignored.Length == 0)
        {
            return CheckResult.Healthy(Rule);
        }

        // Without the "!" rules it drops, libgit2 ignores too much and never too little, so only the files found above
        // are asked about again. Asking about every file with the rules given back took 2.7 s instead of 1.9, for the
        // 10,000 files that a sparse checkout left out, with the .gitignore of "dotnet new gitignore".
        DroppedIgnoreRules.GiveBack(repository, trackedPaths);
        var ignoredFolders = new IgnoredFolders(repository);
        ignored = [.. ignored.Where(ignoredFolders.IsIgnored)];
        if (ignored.Length == 0)
        {
            return CheckResult.Healthy(Rule);
        }

        var groupedFileCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        List<FailureEntry> failures = [];
        foreach (var path in ignored)
        {
            var folder = ignoredFolders.TopmostAbove(path);
            if (folder is null)
            {
                failures.Add(FailureEntry.Path(path));
            }
            else
            {
                groupedFileCounts[folder] = groupedFileCounts.GetValueOrDefault(folder) + 1;
            }
        }

        failures.AddRange(groupedFileCounts.Select(static group => FailureEntry.Folder(group.Key, group.Value)));

        var summary = failures.Count == 1
            ? "1 tracked path matches ignore rules."
            : string.Create(CultureInfo.InvariantCulture, $"{failures.Count} tracked paths match ignore rules.");

        return CheckResult.Failing(Rule, summary, failures, Fixes, ignored);
    }
}
