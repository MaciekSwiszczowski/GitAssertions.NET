using GitAssertions.IgnoreRules;

using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// What the checks read from one open repository. Each part is read when the first check asks for it, and kept for the
/// checks after it: in <see cref="GitAssert.RunAll()"/>, all of them share one walk over the disk.
/// </summary>
/// <remarks>
/// An instance belongs to one call on <see cref="GitAssert"/>, and is used by one thread, while the repository is open.
/// </remarks>
internal sealed class RepositoryContents
{
    private readonly IgnoreFiles _ignoreFiles;

    /// <summary>Reads nothing yet.</summary>
    /// <param name="repository">The open repository. Whoever opened it closes it.</param>
    public RepositoryContents(Repository repository)
    {
        Repository = repository;
        Whole = this;
        _ignoreFiles = new IgnoreFiles(repository.Info.WorkingDirectory);
    }

    private RepositoryContents(RepositoryContents whole, CheckedFolders folders)
        : this(whole.Repository)
    {
        Whole = whole;
        Folders = folders;
    }

    public Repository Repository { get; }

    /// <summary>The folders that everything here is limited to, except the <see cref="Repository"/>.</summary>
    public CheckedFolders Folders { get; } = CheckedFolders.Everything;

    /// <summary>The contents without that limit, or this instance when it has none.</summary>
    public RepositoryContents Whole { get; }

    /// <summary>The entries of the index. A conflicted file has up to three, under one path.</summary>
    public IReadOnlyList<IndexEntry> IndexEntries => field ??= Whole == this
        ? [.. Repository.Index]
        : [.. Whole.IndexEntries.Where(entry => Folders.Contains(PathForRules(entry)))];

    /// <summary>The path of each of the <see cref="IndexEntries"/>.</summary>
    // Stryker disable once Assignment: without the cache the paths are only read again.
    public IReadOnlyList<GitPath> TrackedPaths =>
        field ??= IndexEntries.Select(static entry => new GitPath(entry.Path)).ToArray();

    /// <summary>How many files Git tracks: the <see cref="TrackedPaths"/>, a conflicted one counted once.</summary>
    // Stryker disable once Conditional: the slower way counts the same files.
    public int TrackedFileCount => Repository.Index.IsFullyMerged
        ? Repository.Index.Count
        : TrackedPaths.Distinct().Count();

    /// <summary>The rules of the <c>.gitignore</c> files, for the ones that libgit2 drops or misreads.</summary>
    // Stryker disable once Assignment: without the cache the files are only read again.
    public DroppedIgnoreRules DroppedIgnoreRules =>
        field ??= DroppedIgnoreRules.Read(_ignoreFiles, TrackedPaths);

    /// <summary>The one walk over the working tree. It needs no ignore rule, so it reads none.</summary>
    public WorkingTreeWalk Walk => field ??= WorkingTreeWalk.Run(Repository, Folders.ToWalk);

    /// <summary>The untracked files, which the walk found and the ignore rules let through.</summary>
    public UntrackedFiles UntrackedFiles =>
        field ??= UntrackedFiles.Find(Repository, Walk, TrackedPaths, DroppedIgnoreRules, Folders);

    /// <summary>The rules of every file that Git reads some from, to tell which tracked files they may match.</summary>
    // Stryker disable once Assignment: without the cache the rules are only read again.
    public PossibleIgnoreRules PossibleIgnoreRules =>
        field ??= PossibleIgnoreRules.Read(
            Repository, _ignoreFiles, TrackedPaths.Concat(UntrackedFiles.NewIgnoreFiles));

    /// <summary>
    /// The path of <paramref name="entry"/> as an ignore rule sees it. A submodule is a folder there, and the index
    /// holds it without a slash.
    /// </summary>
    public static GitPath PathForRules(IndexEntry entry)
    {
        return new GitPath(entry.Mode == Mode.GitLink ? $"{entry.Path}/" : entry.Path);
    }

    /// <summary>
    /// The contents of only the folders that <see cref="RunAllOptions.Folders"/> names, or this instance when it names
    /// none.
    /// </summary>
    /// <exception cref="ArgumentException">The repository has no such folder.</exception>
    public RepositoryContents LimitedTo(IReadOnlyCollection<string> folders)
    {
        return folders.Count == 0
            ? this
            : new RepositoryContents(
                this, CheckedFolders.Find(Repository, folders, [.. IndexEntries.Select(PathForRules)]));
    }
}
