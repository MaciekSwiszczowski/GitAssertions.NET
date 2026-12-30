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
    private readonly HashSet<GitPath> _files;
    private readonly HashSet<GitPath> _folders = [];

    /// <summary>
    /// Every file and folder, under its path without regard to letter case. The slash of a folder is left out there,
    /// because a file and a folder can clash too.
    /// </summary>
    private readonly ILookup<string, GitPath> _spellings;

    /// <summary>Collects the names from the paths in the index.</summary>
    /// <param name="trackedPaths">The paths in the index. A conflicted file may be there more than once.</param>
    public TrackedNames(IEnumerable<GitPath> trackedPaths)
    {
        _files = [.. trackedPaths];
        foreach (var file in _files)
        {
            // The folders above one that is there already are there too.
            var folder = file.Parent;
            while (folder.IsFolder && _folders.Add(folder))
            {
                folder = folder.Parent;
            }
        }

        _spellings = _files
            .Concat(_folders)
            .ToLookup(static name => name.WithoutSlash.Value, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Whether <see cref="FindClashes"/> would find a clash among the names in <paramref name="trackedPaths"/>. Nearly
    /// every repository has none, and this answers with one set, where an instance builds two sets and a lookup.
    /// </summary>
    /// <param name="trackedPaths">The paths in the index. A conflicted file may be there more than once.</param>
    public static bool HaveClash(IReadOnlyCollection<GitPath> trackedPaths)
    {
        var names = new HashSet<string>(trackedPaths.Count, StringComparer.OrdinalIgnoreCase);
        var namesBySpan = names.GetAlternateLookup<ReadOnlySpan<char>>();
        foreach (var path in trackedPaths)
        {
            if (!TryAddWithFolders(path, namesBySpan))
            {
                return true;
            }
        }

        return false;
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
            .SelectMany(static spellings => spellings.GroupBy(static name => name.Parent))
            .Where(static siblings => siblings.DistinctBy(static name => name.WithoutSlash).Skip(1).Any())
            .Select(static siblings => new NameClash(
                siblings.Where(static name => !name.IsFolder),
                siblings.Where(static name => name.IsFolder)));
    }

    /// <summary>The tracked files in the folder and in the folders below it, sorted.</summary>
    public GitPath[] FilesBelow(GitPath folder)
    {
        return
        [
            .. _files.Where(file => file.Value.StartsWith(folder.Value, StringComparison.Ordinal))
                .Order(GitPath.Ordinal),
        ];
    }

    /// <summary>True when Git tracks a file in the folder, or below it, in exactly this letter case.</summary>
    public bool HasFolder(GitPath folder)
    {
        return _folders.Contains(folder);
    }

    /// <summary>True when no other tracked file or folder has this path in another letter case.</summary>
    public bool HasOneSpelling(GitPath path)
    {
        return _spellings[path.WithoutSlash.Value].Count() == 1;
    }

    /// <summary>
    /// Adds the file and the folders above it to <paramref name="names"/>, each without its slash. False when one of
    /// them is there already in another letter case.
    /// </summary>
    private static bool TryAddWithFolders(GitPath file, HashSet<string>.AlternateLookup<ReadOnlySpan<char>> names)
    {
        var name = file.AsSpan();
        while (!name.IsEmpty)
        {
            if (names.TryGetValue(name, out var known))
            {
                // The folders above a name that is there already are there too, so there is nothing more to add.
                return name.SequenceEqual(known);
            }

            names.Set.Add(name.Length == file.Length ? file.Value : name.ToString());
            name = name[..Math.Max(name.LastIndexOf('/'), 0)];
        }

        return true;
    }
}
