using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// What the checks read from one open repository. Each part is read when the first check asks for it, and kept for the
/// checks after it: in <see cref="GitAssert.RunAll()"/>, NoUntrackedFiles and NoTrackedIgnoredFiles share one walk over
/// the disk.
/// </summary>
/// <remarks>
/// An instance belongs to one call on <see cref="GitAssert"/>, and is used by one thread, while the repository is open.
/// </remarks>
/// <param name="repository">The open repository. Whoever opened it closes it.</param>
/// <param name="repoPath">The path <paramref name="repository"/> was opened with.</param>
internal sealed class RepositoryContents(Repository repository, string repoPath)
{
    public Repository Repository => repository;

    /// <summary>The entries of the index. A conflicted file has up to three, under one path.</summary>
    public IReadOnlyList<IndexEntry> IndexEntries => field ??= [.. repository.Index];

    /// <summary>The path of each of the <see cref="IndexEntries"/>.</summary>
    // Stryker disable once Assignment: without the cache the paths are only read again.
    public IReadOnlyList<GitPath> TrackedPaths =>
        field ??= IndexEntries.Select(static entry => new GitPath(entry.Path)).ToArray();

    /// <summary>How many files Git tracks: the <see cref="TrackedPaths"/>, a conflicted one counted once.</summary>
    // Stryker disable once Conditional: the slower way counts the same files.
    public int TrackedFileCount => repository.Index.IsFullyMerged
        ? repository.Index.Count
        : TrackedPaths.Distinct().Count();

    /// <summary>The rules of the <c>.gitignore</c> files, for the ones that libgit2 drops or misreads.</summary>
    // Stryker disable once Assignment: without the cache the files are only read again.
    public DroppedIgnoreRules DroppedIgnoreRules =>
        field ??= DroppedIgnoreRules.Read(repository, TrackedPaths);

    /// <summary>Every file on disk that no rule hides, as <see cref="WorkingTreeWalk.FindVisible"/> lists it.</summary>
    public IReadOnlyList<GitPath> VisibleFiles =>
        field ??= WorkingTreeWalk.FindVisible(repository, repoPath, DroppedIgnoreRules);
}
