namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// Random ignore rules for the files of the <see cref="IgnoreRulesTree"/>, for a test that lets git judge how the checks
/// read them (<see cref="RandomIgnoreRulesComparison"/>). All rules of one set are cut from one path, because rules
/// chosen independently rarely meet. The same seed gives the same sets on every machine.
/// </summary>
/// <remarks>
/// <see cref="IgnoreRuleSetGenerator"/> makes rules of the same kind for the property tests, which try other rules in
/// every run.
/// </remarks>
internal sealed class RandomIgnoreRules(int seed)
{
    private const int MaxRulesPerFile = 3;

    /// <summary>Lines that Git reads as no rule at all, or as a rule that matches nothing.</summary>
    private static readonly string[] LinesWithoutEffect = ["", "  ", "# bin/", "/", "!", "!/"];

    private readonly Random _random = new(seed);

    /// <summary>The next set of rules.</summary>
    public IgnoreRuleSet Next()
    {
        var target = Pick(IgnoreRulesTree.Folders[1..]) + Pick(IgnoreRulesTree.Files);
        var lineBreak = _random.Next(2) == 0 ? Lf : CrLf;
        var byteOrderMark = _random.Next(4) == 0 ? "\uFEFF" : string.Empty; // Git skips one at the start of the file
        return new IgnoreRuleSet(folder =>
        {
            var path = target.StartsWith(folder, StringComparison.Ordinal) ? target[folder.Length..] : target;
            var lines = Enumerable.Range(0, _random.Next(MaxRulesPerFile + 1)).Select(_ => NextLine(path) + lineBreak);
            return byteOrderMark + string.Concat(lines);
        });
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
