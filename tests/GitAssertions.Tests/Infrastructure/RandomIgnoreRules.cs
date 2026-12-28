using GitAssertions.Tests.WorkingTree;

namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// Random ignore rules over a small fixed tree of tracked, untracked and deleted files, for a test that lets git judge
/// how the checks read them (<see cref="RandomIgnoreRulesTests"/>). All rules of one set are cut from one path, because
/// rules chosen independently rarely meet. The same seed gives the same sets on every machine.
/// </summary>
/// <remarks>
/// The names are chosen for what they can break: <c>BIN</c> meets <c>bin</c> only where Git ignores case, <c>[id]</c> is
/// a wildcard unless it is escaped, and <c>(app)/.gitignore</c> sorts before the <c>.gitignore</c> of its parent folder,
/// although it must win over it.
/// </remarks>
internal sealed class RandomIgnoreRules(TempRepo repo, int seed)
{
    private const int MaxRulesPerFile = 3;

    private static readonly string[] Folders =
    [
        "", "bin/", "lib/", "src/", "src/bin/", "src/bin/keep/", "src/keep/", "src/(app)/", "src/(app)/bin/", "src/[id]/",
        "src/[id]/bin/", "tools/", "tools/BIN/", "tools/BIN/sub/",
    ];

    private static readonly string[] Files = ["a.txt", "keep.log", "README"];

    private static readonly string[] FoldersWithRules = ["", "src/", "src/(app)/", "src/[id]/", "src/bin/", "tools/"];

    private static readonly string[] Untracked =
        ["src/bin/keep", "src/(app)/bin", "src/[id]/a.txt", "src/keep.log", "tools/BIN/sub", "bin/README", "lib/a.txt"];

    private static readonly string[] Deleted = ["src/keep/README", "src/[id]/bin/README", "lib/keep.log"];

    /// <summary>Lines that Git reads as no rule at all, or as a rule that matches nothing.</summary>
    private static readonly string[] LinesWithoutEffect = ["", "  ", "# bin/", "/", "!", "!/"];

    private readonly Random _random = new(seed);

    /// <summary>
    /// Writes the tree into the repository, every <c>.gitignore</c> tracked, and leaves some files untracked and some
    /// tracked ones deleted.
    /// </summary>
    public async Task CreateTreeAsync()
    {
        foreach (var path in Folders.SelectMany(static folder => Files.Select(file => folder + file)))
        {
            repo.AddFile(path);
        }

        foreach (var folder in FoldersWithRules)
        {
            repo.AddFile($"{folder}.gitignore", string.Empty);
        }

        await repo.GitAsync("add", "--all");

        // Without --literal-pathspecs, git takes [id] for a wildcard here too: https://git-scm.com/docs/git
        await repo.GitAsync(["--literal-pathspecs", "rm", "-r", "--quiet", "--cached", "--", .. Untracked]);
        foreach (var path in Deleted)
        {
            repo.Delete(path);
        }
    }

    /// <summary>
    /// Writes the next set of rules into the <c>.gitignore</c> files, and returns it for a failure message.
    /// </summary>
    public string WriteNextSet()
    {
        var target = Pick(Folders[1..]) + Pick(Files);
        var lineBreak = _random.Next(2) == 0 ? Lf : CrLf;
        var byteOrderMark = _random.Next(4) == 0 ? "\uFEFF" : string.Empty; // Git skips one at the start of the file
        List<string> written = [];
        foreach (var folder in FoldersWithRules)
        {
            var path = target.StartsWith(folder, StringComparison.Ordinal) ? target[folder.Length..] : target;
            string[] lines = [.. Enumerable.Range(0, _random.Next(MaxRulesPerFile + 1)).Select(_ => NextLine(path))];
            repo.AddFile($"{folder}.gitignore", byteOrderMark + string.Concat(lines.Select(line => line + lineBreak)));
            if (lines.Length > 0)
            {
                written.Add($"{folder}.gitignore: {string.Join(" | ", lines)}");
            }
        }

        return string.Join("; ", written);
    }

    /// <summary>A rule cut from <paramref name="path"/>, such as <c>src/bin/</c>, <c>bin</c> or <c>!/src/b*</c>.</summary>
    private string NextLine(string path)
    {
        if (_random.Next(15) == 0)
        {
            return Pick(LinesWithoutEffect);
        }

        var parts = path.Split('/');
        var end = _random.Next(1, parts.Length + 1);
        var start = _random.Next(2) == 0 ? 0 : end - 1; // the last part alone matches at any depth
        var name = string.Join('/', parts[start..end].Select(Vary));

        var negation = _random.Next(5) < 2 ? "!" : string.Empty;
        var anchor = _random.Next(4) == 0 ? "/" : string.Empty;
        var folderOnly = _random.Next(2) == 0 ? "/" : string.Empty;
        var trailingSpace = _random.Next(10) == 0 ? " " : string.Empty; // Git leaves it out of the rule
        return $"{negation}{anchor}{name}{folderOnly}{trailingSpace}";
    }

    private string Vary(string part)
    {
        return _random.Next(14) switch
        {
            0 or 1 => $"[{char.ToUpperInvariant(part[0])}{char.ToLowerInvariant(part[0])}]{part[1..]}",
            2 => $"{part[0]}*",
            3 => $"*{part[1..]}",
            4 => $"?{part[1..]}",
            5 => "*",
            6 => "**",
            7 => Escape(part).ToUpperInvariant(),
            8 => $@"\{part}", // a backslash changes nothing before a plain character
            9 => part,
            _ => Escape(part),
        };
    }

    private T Pick<T>(IReadOnlyList<T> items)
    {
        return items[_random.Next(items.Count)];
    }

    private static string Escape(string part)
    {
        return part.Replace("[", @"\[", StringComparison.Ordinal);
    }
}
