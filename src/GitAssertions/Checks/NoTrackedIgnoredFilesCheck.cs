using System.Globalization;

using GitAssertions.Findings;
using GitAssertions.Fixes;
using GitAssertions.IgnoreRules;
using GitAssertions.WorkingTree;

using LibGit2Sharp;

namespace GitAssertions.Checks;

/// <summary>
/// The NoTrackedIgnoredFiles check: fails for every file in the index that an ignore rule matches, which
/// <c>git ls-files -i -c --exclude-standard</c> lists. A rule hides only files Git does not track, so a file committed
/// before its rule, or forced in with <c>git add -f</c>, stays tracked and is reported.
/// <list type="bullet">
/// <item>libgit2 reads the same rule sources as that command: the repository's <c>.gitignore</c> files,
/// <c>.git/info/exclude</c>, and the file <c>core.excludesFile</c> names. It answers by the rules alone, whether or not
/// the file is tracked.</item>
/// <item>A file a <c>!</c> rule brings back is not ignored, so it is not reported. Where libgit2 reads rules
/// differently from Git, the check makes up for it (<see cref="DroppedIgnoreRules"/>,
/// <see cref="IgnoredFolders"/>).</item>
/// <item>A folder that is itself ignored is one finding, which is one line of the failure message, with its file count:
/// <c>bin/ (12 files)</c>. A command that the message offers takes the whole folder. For <c>git rm -r --cached</c> that
/// never untracks a file the message did not count, because every tracked file in an ignored folder is reported.</item>
/// <item>With <c>bin/*</c> and <c>!bin/keep.txt</c> the folder is not ignored, only what is inside it, so its files are
/// findings of their own.</item>
/// <item>What the message advises depends on whether the file is committed, so the check looks it up in HEAD
/// (<see cref="NoTrackedIgnoredFilesFixes"/>).</item>
/// </list>
/// </summary>
internal static class NoTrackedIgnoredFilesCheck
{
    private const string Rule = nameof(GitCheck.NoTrackedIgnoredFiles);

    public static CheckResult Run(RepositoryContents contents)
    {
        var repository = contents.Repository;

        // In a healthy repository this leaves none, and libgit2 is not asked at all. A conflicted file has up to three
        // index entries under one path.
        var matching = contents.IndexEntries
            .Where(entry => contents.PossibleIgnoreRules.MayIgnore(RepositoryContents.PathForRules(entry)))
            .Select(static entry => new GitPath(entry.Path))
            .Distinct();

        // Without the "!" rules it drops, libgit2 ignores too much and never too little, so only the files it ignores
        // are asked about again below. With a misread rule libgit2 can ignore too little as well, so this first question
        // is left out.
        if (!contents.DroppedIgnoreRules.HasMisreadRule)
        {
            matching = matching.Where(new IgnoredFolders(repository).IsIgnored);
        }

        // An array, because the rules that come into memory next change what libgit2 answers.
        GitPath[] mayBeIgnored = [.. matching];
        if (mayBeIgnored.Length == 0)
        {
            return CheckResult.Healthy(Rule);
        }

        contents.DroppedIgnoreRules.GiveBack(repository);
        var ignoredFolders = new IgnoredFolders(repository);
        GitPath[] ignored =
            [.. WithWholeFolders(mayBeIgnored.Where(ignoredFolders.IsIgnored), ignoredFolders, contents)];
        if (ignored.Length == 0)
        {
            return CheckResult.Healthy(Rule);
        }

        var (findings, committed) = Group(ignored, ignoredFolders, repository.Head.Tip);
        var summary = findings.Count == 1
            ? "1 tracked path matches ignore rules."
            : string.Create(CultureInfo.InvariantCulture, $"{findings.Count} tracked paths match ignore rules.");

        return CheckResult.Failing(Rule, summary, findings, NoTrackedIgnoredFilesFixes.For(committed), ignored);
    }

    /// <summary>
    /// The ignored files, with every other tracked file in the same ignored folders. There are others only when the check
    /// is limited to a part of such a folder (<see cref="RunAllOptions.Folders"/>). The folder is still one finding, and
    /// the commands in the message take all of it, so the message has to count all of it.
    /// </summary>
    private static IEnumerable<GitPath> WithWholeFolders(
        IEnumerable<GitPath> ignored,
        IgnoredFolders ignoredFolders,
        RepositoryContents contents)
    {
        if (contents.Whole == contents)
        {
            return ignored;
        }

        var found = ignored.ToHashSet();
        GitPath[] folders = [.. found.Select(ignoredFolders.TopmostAbove).OfType<GitPath>().Distinct()];
        return contents.Whole.TrackedPaths
            .Where(path => found.Contains(path) || Array.Exists(
                folders, folder => path.AsSpan().StartsWith(folder.AsSpan(), StringComparison.Ordinal)))
            .Distinct();
    }

    /// <summary>
    /// The findings for the ignored files: one for each topmost ignored folder, and one for each file in no such
    /// folder. The second list holds those of them that are committed, which means that <paramref name="head"/> holds
    /// the file, or at least one file of the folder. In a new repository there is no commit yet, so
    /// <paramref name="head"/> is null and nothing is committed.
    /// </summary>
    private static (List<Finding> Findings, HashSet<Finding> Committed) Group(
        GitPath[] ignored,
        IgnoredFolders ignoredFolders,
        Commit? head)
    {
        List<Finding> findings = [];
        HashSet<Finding> committed = [];
        var folders = new Dictionary<GitPath, (int FileCount, bool IsCommitted)>();
        foreach (var path in ignored)
        {
            if (ignoredFolders.TopmostAbove(path) is { } folder)
            {
                // One committed file is enough to make the folder committed, so HEAD is not asked about the rest.
                var (fileCount, isCommitted) = folders.GetValueOrDefault(folder);
                folders[folder] = (fileCount + 1, isCommitted || IsInHead(path));
            }
            else
            {
                Add(Finding.Of(path), IsInHead(path));
            }
        }

        foreach (var (folder, (fileCount, isCommitted)) in folders)
        {
            Add(Finding.Folder(folder, fileCount), isCommitted);
        }

        return (findings, committed);

        bool IsInHead(GitPath path) => head?[path.Value] is not null;

        void Add(Finding finding, bool isCommitted)
        {
            findings.Add(finding);
            if (isCommitted)
            {
                committed.Add(finding);
            }
        }
    }
}
