using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// Finds the files on disk that no ignore rule hides, tracked or not, in one walk over the working tree. The checks
/// compare them with the index: a file the walk finds and the index does not know is untracked, and a tracked file the
/// walk finds is not ignored.
/// </summary>
/// <remarks>
/// libgit2 has no such walk, but it lists the untracked files of a repository. So the repository is opened a second
/// time, with an index file that does not exist, and then every file in it is untracked. That is faster in two ways:
/// <list type="bullet">
/// <item>libgit2 reads the rules of a folder once, for all files in it. Asking it about one tracked file at a time
/// took six times as long as the whole walk, on 100,000 files.</item>
/// <item>No file is read. With the real index, libgit2 reads every tracked file whose size or time is not the one in
/// the index, which is every file of a copied repository.</item>
/// </list>
/// </remarks>
internal static class WorkingTreeWalk
{
    /// <summary>
    /// A file that is never there, in the folder where Git keeps the real index. Nothing creates it: libgit2 writes an
    /// index only when it is told to, and no check does.
    /// </summary>
    private const string MissingIndex = "gitassertions-no-such-index";

    /// <summary>
    /// Every file on disk that no rule hides, with the letter case it has there. A repository inside the working tree,
    /// such as a submodule, is one entry with a trailing slash, <c>lib/</c>. The files in it are its own.
    /// </summary>
    /// <param name="repository">The repository the check has open.</param>
    /// <param name="repoPath">
    /// The path <paramref name="repository"/> was opened with. Only that path leads to the same working tree for sure:
    /// the folder with the Git data can be somewhere else, and <c>core.worktree</c> can name another working tree.
    /// </param>
    /// <param name="rules">The rules that libgit2 drops or misreads, from <paramref name="repository"/>.</param>
    public static GitPath[] FindVisible(Repository repository, string repoPath, DroppedIgnoreRules rules)
    {
        var options = new RepositoryOptions { IndexPath = Path.Combine(repository.Info.Path, MissingIndex) };
        using var withoutIndex = new Repository(repoPath, options);

        // With a misread rule, libgit2 can ignore too little as well, so the shortcut below would miss a file.
        if (rules.HasMisreadRule)
        {
            rules.GiveBack(withoutIndex);
            return FindUntracked(withoutIndex);
        }

        var status = withoutIndex.RetrieveStatus(CreateStatusOptions(includeIgnored: true));

        // Without the "!" rules it drops, libgit2 ignores too much and never too little. So only what this walk ignored
        // can be wrong, and of that only what such a rule may match. A walk with the rules in memory asks about every
        // file, and took three times as long on 10,000 files with the .gitignore of "dotnet new gitignore", where
        // libgit2 drops nothing.
        rules.GiveBack(withoutIndex);
        var ignoredFolders = new IgnoredFolders(withoutIndex);
        return PathsWith(FileStatus.Ignored, status).Where(rules.MayBringBack).All(ignoredFolders.IsIgnored)
            ? PathsWith(FileStatus.NewInWorkdir, status)
            : FindUntracked(withoutIndex);
    }

    /// <summary>
    /// The files that no rule hides and that are not in the index <paramref name="repository"/> was opened with, as
    /// libgit2 lists them.
    /// </summary>
    public static GitPath[] FindUntracked(Repository repository)
    {
        var status = repository.RetrieveStatus(CreateStatusOptions(includeIgnored: false));
        return PathsWith(FileStatus.NewInWorkdir, status);
    }

    /// <summary>
    /// The path of <paramref name="entry"/> as the walk writes it: with a trailing slash for a submodule, which the
    /// index holds without one.
    /// </summary>
    public static GitPath PathInWalk(IndexEntry entry)
    {
        return new GitPath(entry.Mode == Mode.GitLink ? $"{entry.Path}/" : entry.Path);
    }

    private static GitPath[] PathsWith(FileStatus state, RepositoryStatus status)
    {
        return
        [
            .. status.Where(entry => entry.State.HasFlag(state)).Select(static entry => new GitPath(entry.FilePath)),
        ];
    }

    /// <summary>
    /// A new instance per read: <see cref="StatusOptions"/> is mutable, and one <see cref="GitAssert"/> may be shared
    /// by tests that run in parallel, so no two reads may use the same instance.
    /// </summary>
    private static StatusOptions CreateStatusOptions(bool includeIgnored)
    {
        return new StatusOptions
        {
            // An untracked file shows when the working tree is compared with the index. Comparing HEAD with the index
            // is not needed.
            Show = StatusShowOption.WorkDirOnly,
            IncludeUntracked = true,

            // Without this, a new folder is reported as "tmp/", not as the files in it, and the fix commands would
            // name a folder.
            RecurseUntrackedDirs = true,

            // An ignored folder is one entry then, such as "bin/", and not every file in it.
            IncludeIgnored = includeIgnored,
            RecurseIgnoredDirs = false,

            // git status lists a file moved without git mv as a deleted path plus an untracked one. With rename
            // detection on, libgit2 would pair the two, and the new path would no longer read as untracked.
            DetectRenamesInWorkDir = false,
        };
    }
}
