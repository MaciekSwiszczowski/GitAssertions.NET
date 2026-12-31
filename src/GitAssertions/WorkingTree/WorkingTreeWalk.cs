using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// The one walk over the working tree: libgit2 goes through every folder that is not ignored, and compares the files
/// with the index, as <c>git status</c> does. In a large repository that is most of the time of
/// <see cref="GitAssert.RunAll()"/>, so it happens once, in <see cref="Run"/>, and each check takes its part of the
/// answer from here. No other class may ask libgit2 for a status, and a test of this repository makes sure of it.
/// </summary>
/// <remarks>
/// libgit2 reads some ignore rules differently from Git, so <see cref="Untracked"/> and <see cref="Ignored"/> are its
/// answer and not yet Git's. <see cref="UntrackedFiles"/> corrects it, and may look into a few folders again
/// (<see cref="LookAgain"/>). What is edited or deleted does not depend on a rule.
/// </remarks>
internal sealed class WorkingTreeWalk
{
    private readonly Repository _repository;

    private WorkingTreeWalk(Repository repository, IReadOnlyList<GitPath> onlyIn)
    {
        _repository = repository;
        var status = CompareWithIndex(repository, onlyIn);
        Untracked = [.. PathsWith(FileStatus.NewInWorkdir, status)];
        Ignored = [.. PathsWith(FileStatus.Ignored, status)];
        Modified = [.. PathsWith(FileStatus.ModifiedInWorkdir, status)];
        Deleted = [.. PathsWith(FileStatus.DeletedFromWorkdir, status)];
    }

    /// <summary>
    /// The files that libgit2 takes for untracked. A repository inside the working tree that is not a submodule is one
    /// entry with a trailing slash, <c>lib/</c>. The files in it are its own.
    /// </summary>
    public IReadOnlyList<GitPath> Untracked { get; }

    /// <summary>
    /// The files and folders that libgit2 takes for ignored. Such a folder is one entry, <c>bin/</c>. Ignored files are
    /// missing here when they are in an ignored folder that holds a tracked file, or in the root while a rule such as
    /// <c>*</c> matches it: libgit2 walks into these, and says nothing about them.
    /// </summary>
    public IReadOnlyList<GitPath> Ignored { get; }

    /// <summary>The tracked files that differ from the index, by their content or their mode.</summary>
    public IReadOnlyList<GitPath> Modified { get; }

    /// <summary>The tracked files that are gone from the working tree.</summary>
    public IReadOnlyList<GitPath> Deleted { get; }

    /// <summary>Walks through the working tree.</summary>
    /// <param name="repository">
    /// The repository the check has open. It must hold no ignore rule in memory.
    /// </param>
    /// <param name="onlyIn">
    /// The files and folders to look at (<see cref="CheckedFolders.ToWalk"/>). None means everything.
    /// </param>
    public static WorkingTreeWalk Run(Repository repository, IReadOnlyList<GitPath> onlyIn)
    {
        return new WorkingTreeWalk(repository, onlyIn);
    }

    /// <summary>
    /// Asks libgit2 once more, after the caller added ignore rules in memory that change its answer.
    /// </summary>
    /// <param name="onlyIn">The files and folders to look at, ignored or not. None means everything.</param>
    public WorkingTreeWalk LookAgain(IReadOnlyList<GitPath> onlyIn)
    {
        return new WorkingTreeWalk(_repository, onlyIn);
    }

    private static IEnumerable<GitPath> PathsWith(FileStatus state, RepositoryStatus status)
    {
        return status.Where(entry => entry.State.HasFlag(state)).Select(static entry => new GitPath(entry.FilePath));
    }

    /// <summary>Asks libgit2 for every file that is untracked, ignored, or not as it is in the index.</summary>
    private static RepositoryStatus CompareWithIndex(Repository repository, IReadOnlyList<GitPath> onlyIn)
    {
        // A new instance per read: StatusOptions is mutable, and one GitAssert may be shared by tests that run in
        // parallel.
        return repository.RetrieveStatus(new StatusOptions
        {
            // All the checks ask about the working tree and the index. Comparing HEAD with the index is not needed.
            Show = StatusShowOption.WorkDirOnly,
            IncludeUntracked = true,

            // Without this, a new folder is reported as "tmp/", not as the files in it, and the fix commands would name
            // a folder.
            RecurseUntrackedDirs = true,

            // An ignored folder is one entry then, such as "bin/", and not every file in it.
            IncludeIgnored = true,
            RecurseIgnoredDirs = false,

            // git status lists a file moved without git mv as a deleted path plus an untracked one. With rename
            // detection on, libgit2 would pair the two, and no check would report either.
            DetectRenamesInWorkDir = false,

            // Workaround (LibGit2_MissesRepositoryInFolderWithBrackets): libgit2 takes the paths as they are to choose
            // what it walks into, and reads them as patterns all the same to choose which folders it reports. So it
            // would miss the repository "src/[id]/lib/". The pattern "." lets every folder through. Once libgit2 takes
            // the paths as they are there too, the "." goes.
            // The index holds a submodule without a slash, so the paths have none either.
            PathSpec = onlyIn.Count == 0 ? [] : [".", .. onlyIn.Select(static path => path.WithoutSlash.Value)],
            DisablePathSpecMatch = true,
        });
    }
}
