namespace GitAssertions.WorkingTree;

/// <summary>
/// Finds every file in the working tree that Git neither tracks nor ignores. The files that no rule ignores come from
/// <see cref="WorkingTreeWalk"/>, and those that the index holds are left out.
/// </summary>
internal static class UntrackedFiles
{
    public static GitPath[] Find(RepositoryContents contents)
    {
        var comparer = GitPathComparer.For(contents.Repository);
        var tracked = new HashSet<GitPath>(contents.IndexEntries.Count, comparer);
        tracked.UnionWith(contents.IndexEntries.Select(WorkingTreeWalk.PathInWalk));

        // Only a submodule has a trailing slash in the set.
        GitPath[] submodules = [.. tracked.Where(static path => path.IsFolder)];

        // Known gap on Linux, not fixed: two names that are not valid UTF-8 and differ only in the invalid bytes read
        // as the same name. When Git tracks one of them, the other is not reported.
        GitPath[] untracked =
        [
            .. contents.VisibleFiles.Where(path => !tracked.Contains(path) && !IsInSubmodule(path)),
        ];

        // After "git init sub", where the index holds sub/a.txt, the walk stops at "sub/", but Git goes on looking into
        // it for untracked files. libgit2 does so too when it has the real index.
        // Stryker disable once Conditional: the slower way finds the same files.
        return untracked.Any(HoldsTrackedFile)
            ? FindWithIndex(contents)
            : untracked;

        // The folder of a submodule that was never fetched is a plain folder to the walk. To Git, everything in it
        // belongs to the submodule.
        bool IsInSubmodule(GitPath path)
        {
            return submodules.Any(submodule => comparer.IsIn(path, submodule));
        }

        bool HoldsTrackedFile(GitPath path)
        {
            return path.IsFolder && tracked.Any(file => comparer.IsIn(file, path));
        }
    }

    /// <summary>
    /// The same files, found by comparing the working tree with the real index, as <c>git status</c> does. Slower when
    /// the index is stale, because libgit2 then reads the tracked files.
    /// </summary>
    private static GitPath[] FindWithIndex(RepositoryContents contents)
    {
        var repository = contents.Repository;
        contents.DroppedIgnoreRules.GiveBack(repository);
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
