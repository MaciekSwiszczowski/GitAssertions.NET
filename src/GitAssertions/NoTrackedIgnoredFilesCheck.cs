using System.Globalization;

using LibGit2Sharp;

namespace GitAssertions;

/// <summary>
/// The NoTrackedIgnoredFiles check (docs/specification.md, Checks): fails for every file in the index that an ignore
/// rule matches, which <c>git ls-files -i -c --exclude-standard</c> lists. A rule hides only files Git does not track,
/// so a file committed before its rule, or forced in with <c>git add -f</c>, stays tracked and is reported. libgit2
/// reads the same rule sources as that command (the repository's <c>.gitignore</c> files, <c>.git/info/exclude</c>, and
/// the file <c>core.excludesFile</c> names) and answers by the rules alone, whether or not the file is tracked. A file
/// a <c>!</c> rule brings back is not ignored, so it is not reported. Where libgit2 reads <c>!</c> rules differently
/// from Git, the check makes up for it (<see cref="DroppedIgnoreRules"/>, <see cref="IgnoredFolders"/>).
/// <para>
/// A folder that is itself ignored, such as <c>bin/</c>, is one entry, with its file count, and the fix command removes
/// the folder recursively. That never untracks a file the message did not count, because every tracked file in an
/// ignored folder is reported. With <c>bin/*</c> and <c>!bin/keep.txt</c> the folder is not ignored, only what is inside
/// it, so its files are entries of their own. It reads an open repository: <see cref="GitAssert"/> opens one for this
/// check alone, also when <see cref="GitAssert.RunAll"/> calls it, and closes it when the check returns.
/// </para>
/// </summary>
internal static class NoTrackedIgnoredFilesCheck
{
    private const string Rule = "NoTrackedIgnoredFiles";

    private static readonly IReadOnlyList<FixStep> Fixes =
    [
        FixStep.WithPaths("Fix (the files stay on disk), then commit:", "git rm -r --cached"),
    ];

    public static CheckResult Run(Repository repository)
    {
        // A conflicted file has up to three index entries under one path.
        string[] tracked = [.. repository.Index.Select(static entry => entry.Path).Distinct(StringComparer.Ordinal)];
        var ignored = FindIgnored(repository, new IgnoredFolders(repository), tracked);
        if (ignored.Length == 0)
        {
            return CheckResult.Healthy(Rule);
        }

        // Without the "!" rules it drops, libgit2 ignores too much and never too little, so only the files found above
        // are asked about again. Asking about every file with the rules given back took 3.5 s, and this takes 2.3, on
        // 10,000 files with the .gitignore of "dotnet new gitignore", where libgit2 drops nothing (2026-12-26).
        DroppedIgnoreRules.GiveBack(repository, tracked);
        var ignoredFolders = new IgnoredFolders(repository);
        ignored = FindIgnored(repository, ignoredFolders, ignored);
        if (ignored.Length == 0)
        {
            return CheckResult.Healthy(Rule);
        }

        var groupedFileCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        List<FailureEntry> entries = [];
        foreach (var path in ignored)
        {
            var folder = ignoredFolders.TopmostAbove(path);
            if (folder is null)
            {
                entries.Add(FailureEntry.Path(path));
            }
            else
            {
                groupedFileCounts[folder] = groupedFileCounts.GetValueOrDefault(folder) + 1;
            }
        }

        entries.AddRange(groupedFileCounts.Select(static group => FailureEntry.Folder(group.Key, group.Value)));

        var summary = entries.Count == 1
            ? "1 tracked path matches ignore rules."
            : string.Create(CultureInfo.InvariantCulture, $"{entries.Count} tracked paths match ignore rules.");

        return CheckResult.Failing(Rule, summary, entries, Fixes, ignored);
    }

    /// <summary>
    /// The <paramref name="paths"/> that a rule ignores, by themselves or with a folder above them.
    /// </summary>
    private static string[] FindIgnored(Repository repository, IgnoredFolders ignoredFolders, string[] paths)
    {
        return
        [
            .. paths.Where(path =>
                ignoredFolders.TopmostAbove(path) is not null || repository.Ignore.IsPathIgnored(path)),
        ];
    }
}
