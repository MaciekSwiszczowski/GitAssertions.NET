using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// Finds every file in the working tree that Git neither tracks nor ignores. The files that no rule ignores come from
/// <see cref="WorkingTreeWalk"/>, and those that the index holds are left out.
/// </summary>
internal static class UntrackedFiles
{
    public static string[] Find(RepositoryContents contents)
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
            ? FindWithIndex(contents.Repository, contents.TrackedPaths)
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
    private static string[] FindWithIndex(Repository repository, IEnumerable<string> trackedPaths)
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
