namespace GitAssertions.WorkingTree;

/// <summary>
/// The names of the files that Git tracks, and of the folders they are in, which Git does not track by themselves. It
/// finds the names that differ only in letter case (<see cref="FindClashes"/>).
/// </summary>
/// <remarks>
/// It never looks at the disk or at <c>core.ignorecase</c>, so it gives the same answer on every system. Names are
/// compared with <see cref="StringComparer.OrdinalIgnoreCase"/>, which ignores the case of every letter, as Windows
/// does. That is not how Git compares them (<see cref="GitPathComparer"/>): what counts here is which names a disk can
/// hold side by side.
/// </remarks>
internal sealed class TrackedNames
{
    private readonly HashSet<string> _files;

    private readonly HashSet<string> _folders = new(StringComparer.Ordinal);

    /// <summary>Every file and folder, under its path without regard to letter case.</summary>
    private readonly ILookup<string, string> _spellings;

    /// <summary>Collects the names from the paths in the index.</summary>
    /// <param name="trackedPaths">The paths in the index. A conflicted file may be there more than once.</param>
    public TrackedNames(IEnumerable<string> trackedPaths)
    {
        _files = trackedPaths.ToHashSet(StringComparer.Ordinal);
        foreach (var file in _files)
        {
            // The folders above one that is there already are there too.
            var folder = FolderOf(file);
            while (folder.Length > 0 && _folders.Add(folder))
            {
                folder = FolderOf(folder);
            }
        }

        _spellings = _files.Concat(_folders).ToLookup(static name => name, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The folder that holds a file or a folder, without a slash at the end; empty for the root.</summary>
    public static string FolderOf(string path)
    {
        var slash = path.LastIndexOf('/');
        return slash < 0 ? "" : path[..slash];
    }

    /// <summary>
    /// The clashes, in no particular order. Only names in one and the same folder clash. So <c>Src/a.txt</c> and
    /// <c>src/b.txt</c> are one clash, of the folders <c>Src</c> and <c>src</c>, and nothing below the two is compared,
    /// not even <c>Src/a.txt</c> with <c>src/a.txt</c>.
    /// </summary>
    public IEnumerable<NameClash> FindClashes()
    {
        // In a conflict, one name can be a file on one side and a folder on the other. That is one spelling, so it is
        // no clash.
        return _spellings
            .Where(static spellings => spellings.Skip(1).Any())
            .SelectMany(static spellings => spellings.GroupBy(FolderOf, StringComparer.Ordinal))
            .Select(static siblings => siblings.Distinct(StringComparer.Ordinal).ToArray())
            .Where(static siblings => siblings.Length > 1)
            .Select(siblings => new NameClash(siblings.Where(_files.Contains), siblings.Where(_folders.Contains)));
    }

    /// <summary>The tracked files in the folder and in the folders below it, sorted ordinally.</summary>
    public string[] FilesBelow(string folder)
    {
        return
        [
            .. _files.Where(file => file.StartsWith(folder + "/", StringComparison.Ordinal))
                .Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>True when Git tracks a file in the folder, or below it, in exactly this letter case.</summary>
    public bool HasFolder(string folder)
    {
        return _folders.Contains(folder);
    }

    /// <summary>True when no other tracked file or folder has this path in another letter case.</summary>
    public bool HasOneSpelling(string path)
    {
        return _spellings[path].Count() == 1;
    }
}
