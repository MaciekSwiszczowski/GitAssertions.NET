namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// Chooses the random changes that <see cref="RealRepositoriesManualTests"/> makes in a clone. The same seed gives the
/// same changes on every run.
/// </summary>
/// <remarks>
/// A path or a file chosen at random rarely meets an ignore rule, and that is where the checks can go wrong. So most of
/// the choices are aimed there:
/// <list type="bullet">
/// <item>Most new files get a path that is made from a rule of the repository.</item>
/// <item>Half of the tracked files that are changed have the name of a rule
/// (<see cref="FilesNamedByIgnoreRules"/>), or are a .gitignore.</item>
/// <item>One change in five is to the rules themselves. Many of the new rules are about a file that another change
/// touches (<see cref="IgnoreRuleForPath"/>).</item>
/// <item>Many files are changed twice, such as staged and then edited again.</item>
/// </list>
/// Any part of the list can be made without the rest: only a <see cref="RepositoryChange.Then"/> needs another change,
/// and a .gitignore that is deleted or moved gets no new rules.
/// <para>
/// Two changes with a known different answer are left out: a file that is replaced by a link, which NoUnstagedChanges
/// does not report, and a .gitignore that is not in the index and has a <c>!</c> rule, which libgit2 may drop.
/// </para>
/// </remarks>
internal sealed class RandomRepositoryChanges
{
    private const int ChangeCount = 50;

    private const string IgnoreFile = ".gitignore";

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

    /// <summary>What can happen to a file that was changed already, and is still tracked and on disk.</summary>
    private static readonly RepositoryChangeKind[] KindsForSecondChange =
    [
        RepositoryChangeKind.Edit,
        RepositoryChangeKind.EditAndStage,
        RepositoryChangeKind.Delete,
        RepositoryChangeKind.GitMove,
        RepositoryChangeKind.ReplaceWithFolder,
        RepositoryChangeKind.Untrack,
    ];

    /// <summary>Folders that ignore rules often name, and names that are difficult to print or to match.</summary>
    private static readonly string[] NewFolders =
        ["bin", "Bin", "obj", "Debug", "build", "packages", "node_modules", "dist", "logs", ".vs", "docs", "zażółć", "日本", "a b", "[x]"];

    private static readonly string[] NewExtensions = [".txt", ".cs", ".log", ".user", ".dll", ".tmp", ".pyc", ".o", ""];

    private readonly Random _random;

    /// <summary>The tracked files, without links and submodules, in random order.</summary>
    private readonly string[] _files;

    /// <summary>Those of the <see cref="_files"/> that have the name of a rule.</summary>
    private readonly string[] _named;

    /// <summary>The files that can still be changed. It has no .gitignore that gets new rules.</summary>
    private readonly Queue<string> _anyFile;

    /// <summary>Those of <see cref="_anyFile"/> that a rule names, or that are a .gitignore.</summary>
    private readonly Queue<string> _aimedFile;

    /// <summary>The files that were taken from one of the two queues. Each is used once.</summary>
    private readonly HashSet<string> _used = new(StringComparer.Ordinal);

    /// <summary>The paths that were changed or created, for rules about them.</summary>
    private readonly List<string> _touched = [];

    /// <summary>The folders of the tracked files. The root is the empty text.</summary>
    private readonly string[] _folders;

    /// <summary>The .gitignore files that get new rules and lose some. No other change deletes or moves them.</summary>
    private readonly string[] _ruleFiles;

    /// <summary>The rules in the <see cref="_ruleFiles"/>, each with the folder of its .gitignore.</summary>
    private readonly (string Folder, string Rule)[] _removable;

    /// <summary>Every ignore rule, each with the folder of its .gitignore, and those that a change adds.</summary>
    private readonly List<(string Folder, string Rule)> _rules;

    /// <summary>
    /// Every path that is a file, a link or a submodule, or that an earlier change creates. Nothing is created at one of
    /// them or below it. Letter case does not count, as on a Windows disk.
    /// </summary>
    private readonly HashSet<string> _taken;

    /// <summary>The folders of the paths that are created. No file may take the name of one.</summary>
    private readonly HashSet<string> _newFolders = new(StringComparer.OrdinalIgnoreCase);

    private RandomRepositoryChanges(
        int seed,
        string[] files,
        string[] named,
        IEnumerable<string> allPaths,
        (string Folder, string Rule)[] rules)
    {
        _random = new Random(seed);
        _taken = new HashSet<string>(allPaths, StringComparer.OrdinalIgnoreCase);
        _folders = [.. files.Select(FolderOf).Distinct(StringComparer.Ordinal)];
        _random.Shuffle(files);
        _files = files;

        // One .gitignore in four is changed like any other file.
        _ruleFiles = [.. files.Where(file => IsIgnoreFile(file) && _random.Next(4) != 0)];
        _rules = [.. rules];
        _removable = [.. rules.Where(rule => _ruleFiles.Contains(Join(rule.Folder, IgnoreFile), StringComparer.Ordinal))];

        var namedByRule = named.ToHashSet(StringComparer.Ordinal);
        _named = [.. files.Where(namedByRule.Contains)];
        string[] changeable = [.. files.Except(_ruleFiles, StringComparer.Ordinal)];
        _anyFile = new Queue<string>(changeable);
        _aimedFile = new Queue<string>(changeable.Where(file => IsIgnoreFile(file) || namedByRule.Contains(file)));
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
        var named = await FilesNamedByIgnoreRules.FindAsync(clone, rules);

        var choice = new RandomRepositoryChanges(seed, files, named, paths, rules);
        return [.. Enumerable.Range(1, ChangeCount).Select(choice.Next).OfType<RepositoryChange>()];
    }

    /// <summary>The next change, or null when what was made up cannot be used.</summary>
    private RepositoryChange? Next(int number)
    {
        return _random.Next(10) switch
        {
            < 4 => ChangeFile(number),
            < 6 => ChangeRules(),
            _ => CreateFile(number),
        };
    }

    private RepositoryChange? ChangeFile(int number)
    {
        var queue = _aimedFile.Count > 0 && _random.Next(2) == 0 ? _aimedFile : _anyFile;
        string? file;
        do
        {
            if (!queue.TryDequeue(out file))
            {
                return null;
            }
        }
        while (!_used.Add(file));

        var kind = Any(KindsForTrackedFile);
        if (IsIgnoreFile(file))
        {
            // Untracked, it would be the known difference of the remarks. And nobody makes a folder of that name.
            return kind is RepositoryChangeKind.Untrack or RepositoryChangeKind.ReplaceWithFolder
                ? null
                : Change(kind, file, $"moved{number}.txt");
        }

        return Change(kind, file, $"moved{number}.txt") is { } change ? WithSecondChange(change, number) : null;
    }

    /// <summary>The change of a tracked file, or null when it is a move and the new path is taken.</summary>
    private RepositoryChange? Change(RepositoryChangeKind kind, string file, string newName)
    {
        return kind switch
        {
            RepositoryChangeKind.Move => MoveTo($"{file}.moved"),
            RepositoryChangeKind.GitMove => MoveTo(Join(FolderOf(file), newName)),
            _ => new RepositoryChange(kind, file),
        };

        RepositoryChange? MoveTo(string newPath) =>
            TryTake(newPath) ? new RepositoryChange(kind, file, newPath) : null;
    }

    /// <summary>
    /// The change, and for half of them a second one: a rule about the same path, or another change of the same file.
    /// </summary>
    private RepositoryChange WithSecondChange(RepositoryChange change, int number)
    {
        var path = change.NewPath ?? change.Path;
        _touched.Add(path);
        return _random.Next(4) switch
        {
            0 => change with { Then = AddRulesAbout(path) },
            1 => change with { Then = SecondChange() },
            _ => change,
        };

        RepositoryChange? SecondChange() => change.Kind switch
        {
            // The file is gone, and comes back with other content.
            RepositoryChangeKind.Delete or RepositoryChangeKind.Move => new RepositoryChange(
                Any([RepositoryChangeKind.Create, RepositoryChangeKind.CreateAndStage]), change.Path),

            RepositoryChangeKind.Untrack => new RepositoryChange(RepositoryChangeKind.Delete, path),
            RepositoryChangeKind.Create or RepositoryChangeKind.ReplaceWithFolder => null,
            _ => Change(Any(KindsForSecondChange), path, $"moved{number}-again.txt"),
        };
    }

    private RepositoryChange? ChangeRules()
    {
        switch (_random.Next(8))
        {
            case 0 when _removable.Length > 0:
                var (folder, rule) = Any(_removable);
                return new RepositoryChange(
                    RepositoryChangeKind.RemoveRule, Join(folder, IgnoreFile), Rules: rule);

            // Such as a typing mistake in the last rule, and an editor that saves the file with other line breaks.
            case 1 when _ruleFiles.Length > 0:
                return new RepositoryChange(
                    Any([RepositoryChangeKind.EditWithSameSize, RepositoryChangeKind.ChangeLineBreaks]),
                    Any(_ruleFiles));

            default:
                var paths = _random.Next(4) switch
                {
                    0 or 1 when _touched.Count > 0 => [.. _touched],
                    2 when _named.Length > 0 => _named,
                    _ => _files,
                };
                return AddRulesAbout(Any(paths));
        }
    }

    /// <summary>
    /// Rules about the path in a .gitignore above it, or in a new one there. Null when the new one cannot be made.
    /// </summary>
    private RepositoryChange? AddRulesAbout(string path)
    {
        string[] folders = [string.Empty, .. FoldersAbove(path)];
        string[] files = [.. folders.Select(static folder => Join(folder, IgnoreFile))];
        string[] existing = [.. files.Intersect(_ruleFiles, StringComparer.Ordinal)];
        var isNew = existing.Length == 0 || _random.Next(4) == 0;
        var file = Any(isNew ? files : existing);
        if (isNew && !TryTake(file))
        {
            return null;
        }

        var rules = IgnoreRuleForPath.Choose(_random, FolderOf(file), path);
        var lines = rules.Split(Lf);
        _rules.AddRange(lines.Select(line => (FolderOf(file), line)));
        var kind = isNew
            ? lines.Any(static line => line.StartsWith('!')) || _random.Next(2) == 0
                ? RepositoryChangeKind.CreateIgnoreFileAndStage
                : RepositoryChangeKind.CreateIgnoreFile
            : RepositoryChangeKind.AddRules;
        return new RepositoryChange(kind, file, Rules: rules);
    }

    private RepositoryChange? CreateFile(int number)
    {
        var path = _rules.Count > 0 && _random.Next(4) != 0 ? PathFromRule(number) : PathInAnyFolder(number);
        if (path is null || !TryTake(path))
        {
            return null;
        }

        var kind = _random.Next(4) == 0 ? RepositoryChangeKind.CreateAndStage : RepositoryChangeKind.Create;
        return WithSecondChange(new RepositoryChange(kind, path), number);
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
        var (folder, rule) = negated.Length > 0 && _random.Next(2) == 0 ? Any(negated) : Any(_rules);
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
        string[] above = [.. FoldersAbove(path)];
        if (_taken.Contains(path)
            || _newFolders.Contains(path)
            || _folders.Any(folder => $"{folder}/".StartsWith($"{path}/", StringComparison.OrdinalIgnoreCase))
            || above.Any(_taken.Contains))
        {
            return false;
        }

        _taken.Add(path);
        _newFolders.UnionWith(above);
        return true;
    }

    private static bool IsIgnoreFile(string path)
    {
        return string.Equals(Path.GetFileName(path), IgnoreFile, StringComparison.Ordinal);
    }

    private T Any<T>(IReadOnlyList<T> items)
    {
        return items[_random.Next(items.Count)];
    }

    /// <summary>The folders above the path, the nearest first, without the root.</summary>
    private static IEnumerable<string> FoldersAbove(string path)
    {
        for (var folder = FolderOf(path); folder.Length > 0; folder = FolderOf(folder))
        {
            yield return folder;
        }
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
