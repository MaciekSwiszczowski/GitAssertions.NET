namespace GitAssertions.WorkingTree;

/// <summary>
/// Names in one folder of the repository that Git tracks and that differ only in letter case, such as <c>Notes.txt</c>
/// and <c>notes.txt</c>. Git and Linux keep them apart. Windows, and macOS by default, take them for one name.
/// </summary>
/// <param name="files">The names that are files, as paths from the root of the repository.</param>
/// <param name="folders">The names that are folders, as such paths.</param>
internal sealed class NameClash(IEnumerable<GitPath> files, IEnumerable<GitPath> folders)
{
    public IReadOnlyList<GitPath> Files { get; } = [.. files.Order(GitPath.Ordinal)];

    public IReadOnlyList<GitPath> Folders { get; } = [.. folders.Order(GitPath.Ordinal)];

    /// <summary>All the names, sorted: <c>Docs</c> and <c>docs/</c>.</summary>
    public IReadOnlyList<GitPath> Names => [.. Files.Concat(Folders).Order(GitPath.Ordinal)];
}
