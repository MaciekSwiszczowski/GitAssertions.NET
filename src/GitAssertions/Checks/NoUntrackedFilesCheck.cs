using System.Globalization;

using GitAssertions.Messages;
using GitAssertions.WorkingTree;

using LibGit2Sharp;

namespace GitAssertions.Checks;

/// <summary>
/// The NoUntrackedFiles check: fails for every file in the working tree that Git neither tracks nor ignores. The files
/// that no rule ignores come from <see cref="WorkingTreeWalk"/>, and the check leaves out those that the index holds.
/// </summary>
internal static class NoUntrackedFilesCheck
{
    private const string Rule = "NoUntrackedFiles";

    private static readonly IReadOnlyList<FixStep> Fixes =
    [
        FixStep.WithPaths("Fix:", "git add"),

        // The second sentence is always printed, whatever the files are called: the library does not guess which file
        // holds a secret.
        FixStep.TextOnly(
            "Or ignore them: add the paths to .gitignore. " +
            "Do this for any file with a password or a key in it."),

        // Deleting an untracked file cannot be undone, because Git never stored its content. So it is said in words,
        // last, and never given as a command. There is then nothing to paste, and no broader command, such as
        // git clean -fd, to reach for.
        FixStep.TextOnly(
            "Or delete them, if they are not needed. Deleting cannot be undone, " +
            "so an agent may need a person to confirm it."),
    ];

    public static CheckResult Run(RepositoryContents contents)
    {
        var paths = FindUntracked(contents);
        if (paths.Length == 0)
        {
            return CheckResult.Healthy(Rule);
        }

        var summary = paths.Length == 1
            ? "1 untracked file found."
            : string.Create(CultureInfo.InvariantCulture, $"{paths.Length} untracked files found.");

        return CheckResult.Failing(Rule, summary, [.. paths.Select(FailureEntry.Path)], Fixes, paths);
    }

    private static string[] FindUntracked(RepositoryContents contents)
    {
        var comparer = GitPathComparer.For(contents.Repository);
        var tracked = contents.IndexEntries.Select(WorkingTreeWalk.PathOnDisk).ToHashSet(comparer);

        // Known gap on Linux, not fixed: two names that are not valid UTF-8 and differ only in the invalid bytes read
        // as the same name. When Git tracks one of them, the other is not reported.
        string[] untracked =
        [
            .. contents.VisibleFiles.Where(path => !tracked.Contains(path) && !IsInSubmodule(path)),
        ];

        // After "git init sub", where the index holds sub/a.txt, the walk stops at "sub/", but Git goes on looking into
        // it for untracked files. libgit2 does so too when it has the real index.
        // Stryker disable once Conditional: the slower way finds the same files.
        return untracked.Any(HoldsTrackedFile)
            ? FindUntrackedWithIndex(contents.Repository, contents.TrackedPaths)
            : untracked;

        // The folder of a submodule that was never fetched is a plain folder to the walk. To Git, everything in it
        // belongs to the submodule. Only a submodule has a trailing slash in the set.
        bool IsInSubmodule(string path)
        {
            for (var slash = path.IndexOf('/', StringComparison.Ordinal);
                 slash >= 0;
                 slash = path.IndexOf('/', slash + 1))
            {
                if (tracked.Contains(path[..(slash + 1)]))
                {
                    return true;
                }
            }

            return false;
        }

        bool HoldsTrackedFile(string path)
        {
            // Stryker disable once Equality: a tracked path as long as this one would be it, and this one is untracked.
            return path.EndsWith('/')
                && tracked.Any(file => file.Length > path.Length && comparer.Equals(file[..path.Length], path));
        }
    }

    /// <summary>
    /// The same files, found by comparing the working tree with the real index, as <c>git status</c> does. Slower when
    /// the index is stale, because libgit2 then reads the tracked files.
    /// </summary>
    private static string[] FindUntrackedWithIndex(Repository repository, IEnumerable<string> trackedPaths)
    {
        DroppedIgnoreRules.GiveBack(repository, trackedPaths);
        var ignoredFolders = new IgnoredFolders(repository);

        // libgit2 walks into an ignored folder that holds a tracked file, and lists what a "!" rule matches there. In
        // Git the ignored folder decides, so those files are left out.
        return
        [
            .. WorkingTreeWalk.FindUntracked(repository)
                .Where(path => ignoredFolders.TopmostAbove(path) is null),
        ];
    }
}
