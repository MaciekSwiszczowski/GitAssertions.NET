namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// Chooses the random changes that <see cref="RealRepositoriesManualTests"/> makes in a clone. The same seed gives the
/// same changes on every run. Half of them create a file, and most of its paths are made from the ignore rules of the
/// repository itself, because a path chosen at random rarely meets a rule.
/// </summary>
/// <remarks>
/// Two changes with a known different answer are left out: a file that is replaced by a link, which NoUnstagedChanges
/// does not report, and a .gitignore that is no longer in the index, whose <c>!</c> rules libgit2 may drop. No file is
/// touched twice, so any part of the list can be made without the rest.
/// </remarks>
internal sealed class RandomRepositoryChanges
{
    private const int ChangeCount = 50;

    /// <summary>The kinds for a tracked file. A kind that is here twice is chosen twice as often.</summary>
    private static readonly RepositoryChangeKind[] KindsForTrackedFile =
    [
        RepositoryChangeKind.Edit,
        RepositoryChangeKind.Edit,
        RepositoryChangeKind.EditWithSameSize,
        RepositoryChangeKind.SaveUnchanged,
        RepositoryChangeKind.ChangeLineBreaks,
        RepositoryChangeKind.Delete,
        RepositoryChangeKind.Delete,
        RepositoryChangeKind.Move,
        RepositoryChangeKind.GitMove,
        RepositoryChangeKind.ReplaceWithFolder,
        RepositoryChangeKind.Untrack,
        RepositoryChangeKind.EditAndStage,
    ];

    /// <summary>Folders that ignore rules often name, and names that are difficult to print or to match.</summary>
    private static readonly string[] NewFolders =
        ["bin", "Bin", "obj", "Debug", "build", "packages", "node_modules", "dist", "logs", ".vs", "docs", "zażółć", "日本", "a b", "[x]"];

    private static readonly string[] NewExtensions = [".txt", ".cs", ".log", ".user", ".dll", ".tmp", ".pyc", ".o", ""];

    private readonly Random _random;

    /// <summary>The tracked files, without links and submodules, in random order. Each is used once.</summary>
    private readonly Queue<string> _files;

    /// <summary>The folders of the tracked files. The root is the empty text.</summary>
    private readonly string[] _folders;

    /// <summary>The ignore rules, each with the folder of its .gitignore.</summary>
    private readonly (string Folder, string Rule)[] _rules;

    /// <summary>
    /// Every path that is a file, a link or a submodule, or that an earlier change creates. Nothing is created at one of
    /// them or below it. Letter case does not count, as on a Windows disk.
    /// </summary>
    private readonly HashSet<string> _taken;

    /// <summary>The folders of the paths that are created. No file may take the name of one.</summary>
    private readonly HashSet<string> _newFolders = new(StringComparer.OrdinalIgnoreCase);

    private RandomRepositoryChanges(int seed, string[] files, IEnumerable<string> allPaths, (string, string)[] rules)
    {
        _random = new Random(seed);
        _taken = new HashSet<string>(allPaths, StringComparer.OrdinalIgnoreCase);
        _folders = [.. files.Select(FolderOf).Distinct(StringComparer.Ordinal)];
        _rules = rules;
        _random.Shuffle(files);
        _files = new Queue<string>(files);
    }

    /// <summary>The changes for <paramref name="seed"/>, chosen from the files and the rules of an unchanged clone.</summary>
    public static async Task<IReadOnlyList<RepositoryChange>> ChooseAsync(RealClone clone, int seed)
    {
        // "100644 <hash> 0<tab><path>". A mode that starts with 100 is a file, 120000 a link and 160000 a submodule.
        var entries = await clone.PathsAsync("ls-files", "-z", "--stage");
        var paths = entries.Select(static entry => entry[(entry.IndexOf('\t', StringComparison.Ordinal) + 1)..]);
        string[] files =
        [
            .. entries.Where(static entry => entry.StartsWith("100", StringComparison.Ordinal))
                .Select(static entry => entry[(entry.IndexOf('\t', StringComparison.Ordinal) + 1)..]),
        ];

        var rules = files.Where(IsIgnoreFile)
            .SelectMany(file => File.ReadLines(clone.FullPath(file))
                .Select(static line => line.Trim())
                .Where(static line => line.Length > 0 && line[0] != '#')
                .Select(line => (FolderOf(file), line)))
            .ToArray();

        var choice = new RandomRepositoryChanges(seed, files, paths, rules);
        return [.. Enumerable.Range(1, ChangeCount).Select(choice.Next).OfType<RepositoryChange>()];
    }

    /// <summary>The next change, or null when the path that was made up cannot be used.</summary>
    private RepositoryChange? Next(int number)
    {
        if (_random.Next(2) == 0 && _files.TryDequeue(out var file))
        {
            var kind = Any(KindsForTrackedFile);
            if (kind == RepositoryChangeKind.Untrack && IsIgnoreFile(file))
            {
                return null;
            }

            return kind switch
            {
                RepositoryChangeKind.Move => MoveTo($"{file}.moved"),
                RepositoryChangeKind.GitMove => MoveTo(Join(FolderOf(file), $"moved{number}.txt")),
                _ => new RepositoryChange(kind, file),
            };

            RepositoryChange? MoveTo(string newPath) =>
                TryTake(newPath) ? new RepositoryChange(kind, file, newPath) : null;
        }

        var path = _rules.Length > 0 && _random.Next(4) != 0 ? PathFromRule(number) : PathInAnyFolder(number);
        if (path is null || !TryTake(path))
        {
            return null;
        }

        return new RepositoryChange(
            _random.Next(4) == 0 ? RepositoryChangeKind.CreateAndStage : RepositoryChangeKind.Create,
            path);
    }

    private string PathInAnyFolder(int number)
    {
        var folder = _random.Next(3) == 0 ? Any(_folders) : Join(Any(_folders), Any(NewFolders));
        return Join(folder, $"new{number}{Any(NewExtensions)}");
    }

    /// <summary>
    /// A path that one of the rules may match, such as <c>src/bin/new7.txt</c> for <c>[Bb]in/</c>. Every second one is
    /// from a <c>!</c> rule, if there are any, because those are where libgit2 differs from git.
    /// </summary>
    private string? PathFromRule(int number)
    {
        (string Folder, string Rule)[] negated = [.. _rules.Where(static rule => rule.Rule.StartsWith('!'))];
        var (folder, rule) = Any(negated.Length > 0 && _random.Next(2) == 0 ? negated : _rules);
        var name = rule.TrimStart('!');
        if (IgnoreRuleExample.For(name.Trim('/')) is not { } path)
        {
            return null;
        }

        // A rule with a slash before its end is about one place, and any other about every folder below its file.
        if (!name.TrimEnd('/').Contains('/', StringComparison.Ordinal) && _random.Next(2) == 0)
        {
            var start = folder.Length == 0 ? string.Empty : $"{folder}/";
            string[] below = [.. _folders.Where(any => any.StartsWith(start, StringComparison.Ordinal))];
            folder = below.Length > 0 ? Any(below) : folder;
        }

        path = Join(folder, path);
        return rule.EndsWith('/') || _random.Next(3) == 0 ? $"{path}/new{number}.txt" : path;
    }

    /// <summary>
    /// Reserves a path for a new file, unless something else has it or a part of it: then a file would have to be a
    /// folder too.
    /// </summary>
    private bool TryTake(string path)
    {
        List<string> above = [];
        for (var folder = FolderOf(path); folder.Length > 0; folder = FolderOf(folder))
        {
            above.Add(folder);
        }

        if (_taken.Contains(path)
            || _newFolders.Contains(path)
            || _folders.Any(folder => $"{folder}/".StartsWith($"{path}/", StringComparison.OrdinalIgnoreCase))
            || above.Exists(_taken.Contains))
        {
            return false;
        }

        _taken.Add(path);
        _newFolders.UnionWith(above);
        return true;
    }

    private static bool IsIgnoreFile(string path)
    {
        return string.Equals(Path.GetFileName(path), ".gitignore", StringComparison.Ordinal);
    }

    private T Any<T>(T[] items)
    {
        return items[_random.Next(items.Length)];
    }

    private static string Join(string folder, string name)
    {
        return folder.Length == 0 ? name : $"{folder}/{name}";
    }

    private static string FolderOf(string path)
    {
        var slash = path.LastIndexOf('/');
        return slash < 0 ? string.Empty : path[..slash];
    }
}
