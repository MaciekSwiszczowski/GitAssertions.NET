namespace GitAssertions.WorkingTree;

/// <summary>
/// Names in one folder of the repository that Git tracks and that differ only in letter case, such as <c>Notes.txt</c>
/// and <c>notes.txt</c>. Git and Linux keep them apart. Windows, and macOS by default, take them for one name.
/// </summary>
/// <param name="files">The names that are files, as paths from the root of the repository.</param>
/// <param name="folders">The names that are folders, as such paths without a slash at the end.</param>
internal sealed class NameClash(IEnumerable<string> files, IEnumerable<string> folders)
{
    public IReadOnlyList<string> Files { get; } = [.. files.Order(StringComparer.Ordinal)];

    public IReadOnlyList<string> Folders { get; } = [.. folders.Order(StringComparer.Ordinal)];

    /// <summary>
    /// All the names, sorted ordinally, a folder with a slash at the end: <c>Docs</c> and <c>docs/</c>.
    /// </summary>
    public IReadOnlyList<string> Names =>
        [.. Files.Concat(Folders.Select(static folder => folder + "/")).Order(StringComparer.Ordinal)];
}
