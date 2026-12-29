using CsCheck;

namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// Makes random ignore rules for the property tests. Such a test says what must hold for any rules, and CsCheck, the
/// library that runs it, tries one <see cref="IgnoreRuleSet"/> after the other. All rules of one set are cut from one
/// path of the <see cref="IgnoreRulesTree"/>, because rules chosen independently rarely meet.
/// </summary>
/// <remarks>
/// When a set fails, CsCheck goes on with smaller sets only, and reports the smallest it found that fails. The code below
/// says what is smaller. Each <c>from</c> counts more than the ones after it, so fewer rules come first. In a list of
/// choices, an earlier one is smaller than a later one, so the plainest is always the first.
/// </remarks>
internal static class IgnoreRuleSetGenerator
{
    private const int MaxRules = 6;

    /// <summary>
    /// The characters of a typing error: each has a meaning of its own in a rule, or is not seen at its end. A vertical
    /// tab and a form feed are left out. Known defect, not fixed: libgit2, the library that reads the rules for the
    /// checks, never returns from a file in which a rule starts with one.
    /// </summary>
    private static readonly Gen<string> OddCharacter =
        Gen.OneOf(@"\", "\t", " ", "/", "*", "?", "[", "]", "!", "#", "-");

    /// <summary>Rules as a person means to write them.</summary>
    public static readonly Gen<IgnoreRuleSet> Correct = SetsOf(RuleFor);

    /// <summary>The same rules, but about one in four has a typing error: one character too many, anywhere.</summary>
    public static readonly Gen<IgnoreRuleSet> Mistyped =
        SetsOf(static path => Gen.Frequency((3, RuleFor(path)), (1, RuleFor(path).SelectMany(WithTypingError))));

    private static Gen<IgnoreRuleSet> SetsOf(Func<string, Gen<string>> ruleFor)
    {
        return
            from count in Gen.Int[1, MaxRules]
            from path in Gen.OneOf(Gen.OneOf(IgnoreRulesTree.Folders[1..]), Gen.OneOf(IgnoreRulesTree.FilePaths))
            from rules in RuleInAnyFile(path, ruleFor).Array[count]
            from lineBreak in Gen.OneOf(Lf, CrLf)
            select new IgnoreRuleSet(folder => string.Concat(
                rules.Where(rule => rule.Folder == folder).Select(rule => rule.Text + lineBreak)));
    }

    /// <summary>
    /// A rule for <paramref name="path"/>, and the folder of the <c>.gitignore</c> that holds it: one of the folders
    /// above the path, because a rule reaches only what is below its file.
    /// </summary>
    private static Gen<(string Folder, string Text)> RuleInAnyFile(string path, Func<string, Gen<string>> ruleFor)
    {
        string[] folders =
        [
            .. IgnoreRulesTree.FoldersWithRules
                .Where(folder => path.StartsWith(folder, StringComparison.Ordinal) && path != folder),
        ];
        return
            from folder in Gen.OneOf(folders)
            from text in ruleFor(path[folder.Length..]).Where(text => folder.Length > 0 || !IgnoresEveryFolder(text))
            select (folder, text);
    }

    /// <summary>
    /// Whether <paramref name="rule"/> is <c>*/</c>, or says the same with more stars or slashes. Known defect, not
    /// fixed: with such a rule in the root, NoUntrackedFiles misses the untracked files that lie directly in the root,
    /// because libgit2 takes the root itself for an ignored folder. A property test would fail on it now and then,
    /// whatever was changed, so no set has such a rule there.
    /// </summary>
    private static bool IgnoresEveryFolder(string rule)
    {
        return rule.TrimEnd(' ') is [.., '/'] pattern && pattern.All(static character => character is '*' or '/');
    }

    /// <summary>
    /// A rule that a person could write for <paramref name="path"/>, such as <c>src/bin/</c>, <c>bin</c> or
    /// <c>!/src/b*</c>.
    /// </summary>
    private static Gen<string> RuleFor(string path)
    {
        var names = path.TrimEnd('/').Split('/');
        return
            from end in Gen.Frequency((3, Gen.Const(names.Length)), (1, Gen.Int[1, names.Length]))
            from start in Gen.OneOf(end - 1, 0) // the last name alone matches at any depth
            from pattern in PatternFor(names[start..end])
            from slash in end == names.Length && !path.EndsWith('/') // a file has none
                ? Gen.Const(string.Empty)
                : Gen.OneOf("/", string.Empty)
            from negation in Gen.Frequency((3, string.Empty), (2, "!"))
            from anchor in start > 0 ? Gen.Const(string.Empty) : Gen.Frequency((3, string.Empty), (1, "/"))
            from trailingSpace in Gen.Frequency((4, string.Empty), (1, " ")) // Git leaves it out of the rule
            select $"{negation}{anchor}{pattern}{slash}{trailingSpace}";
    }

    private static Gen<string> PatternFor(string[] names)
    {
        return names.Select(PatternFor)
            .Aggregate(static (above, name) => Gen.Select(above, name, static (left, right) => $"{left}/{right}"));
    }

    /// <summary>One name of a path as a rule can write it: as it is, or with a wildcard, or in another case.</summary>
    private static Gen<string> PatternFor(string name)
    {
        var plain = name.Replace("[", @"\[", StringComparison.Ordinal);
        return Gen.Frequency(
            (10, plain),
            (3, plain.ToUpperInvariant()),
            (3, $@"\{name}"), // a backslash changes nothing before a plain character
            (1, name),
            (1, "*"),
            (1, "**"),
            (1, $"{name[0]}*"),
            (1, $"*{name[1..]}"),
            (1, $"?{name[1..]}"),
            (2, $"[{char.ToUpperInvariant(name[0])}{char.ToLowerInvariant(name[0])}]{name[1..]}"));
    }

    private static Gen<string> WithTypingError(string rule)
    {
        return Gen.Select(Gen.Int[0, rule.Length], OddCharacter, (place, character) => rule.Insert(place, character));
    }
}
