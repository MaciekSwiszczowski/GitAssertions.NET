using LibGit2Sharp;

namespace GitAssertions.IgnoreRules;

/// <summary>
/// The rules of a repository's <c>.gitignore</c> files, to repair two errors of libgit2, the C library that reads the
/// repository for the checks: it drops some <c>!</c> rules, and it misreads a rule with a typing error at its end.
/// <see cref="GiveBack"/> makes up for both.
/// <para>
/// A <c>!</c> rule in a <c>.gitignore</c> file takes something back from an earlier rule: with <c>[Bb]in/</c> and
/// <c>!/tools/bin/</c>, Git ignores every <c>bin</c> folder but <c>tools/bin/</c>.
/// </para>
/// <para>
/// libgit2 throws a <c>!</c> rule without a wildcard away when it finds no earlier rule in the same file that it
/// negates, and it overlooks many: with the two rules above it still ignores <c>tools/bin/</c>. A check would then
/// report the tracked files in that folder, and miss the untracked ones.
/// </para>
/// <para>
/// A rule such as <c>secrets\</c>, with a backslash at its end instead of a slash, matches nothing in Git. libgit2
/// takes it for <c>secrets</c>, or joins it with the rule in the next line (<see cref="IgnoreRule.IsMisread"/>). A
/// check would then miss an untracked key in that folder.
/// </para>
/// <para>
/// Only <c>.gitignore</c> files are repaired. A rule dropped from <c>.git/info/exclude</c>, or from the file
/// <c>core.excludesFile</c> names, stays dropped, and a misread one stays misread.
/// </para>
/// <para>
/// Workaround (LibGit2_DropsNegatedRule): the first error is https://github.com/libgit2/libgit2/issues/7284, and
/// <see cref="MisreadIgnoreRuleWorkaround"/> is about the second. Once libgit2 has neither, delete this class, what uses
/// it, <see cref="IgnoreRule.MovedToRootFrom"/>, and every <c>ResetAllTemporaryRules</c>.
/// </para>
/// </summary>
internal sealed class DroppedIgnoreRules
{
    private readonly IgnoreRule[] _rules;

    /// <summary>The last name in each <c>!</c> rule, for <see cref="MayBringBack"/>.</summary>
    private readonly HashSet<string> _negatedNames;

    /// <summary>Sorts out what the checks ask about the rules.</summary>
    /// <param name="rules">Every rule, as if it stood in the root file, in Git's order: the last match wins.</param>
    private DroppedIgnoreRules(IgnoreRule[] rules)
    {
        _rules = rules;
        HasMisreadRule = rules.Any(static rule => rule.IsMisread);

        // A wildcard in a name needs no care, because libgit2 drops no rule that has one.
        _negatedNames = rules
            .Where(static rule => rule.IsNegated)
            .Select(static rule => LastName(rule.Pattern).ToString())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Whether libgit2 misreads one of the rules. Until <see cref="GiveBack"/> it can then ignore too much and too
    /// little. Without such a rule it can only ignore too much, so what it does not ignore needs no second question.
    /// </summary>
    public bool HasMisreadRule { get; }

    /// <summary>Whether there is a <c>!</c> rule at all. Without one, nothing is ever brought back.</summary>
    public bool HasNegatedRule => _negatedNames.Count > 0;

    /// <summary>Reads the rules from disk. It changes nothing in how libgit2 answers.</summary>
    /// <param name="files">Reads the rules of one file.</param>
    /// <param name="trackedPaths">
    /// Every path in the index, which names the <c>.gitignore</c> files without a walk through the working tree. So a
    /// <c>.gitignore</c> that is not in the index yet is not repaired.
    /// </param>
    public static DroppedIgnoreRules Read(IgnoreFiles files, IEnumerable<GitPath> trackedPaths)
    {
        // The last match wins, and in Git a deeper file wins over the ones above it, so the root file goes first. The
        // folders are sorted, not the paths: "src/(app)/.gitignore" sorts before "src/.gitignore".
        // Known defect on Windows, not fixed: when the index spells one folder both "src/" and "Src/", "Src/sub/" sorts
        // before its parent "src/", because capital letters sort first, and the parent's rules win.
        // Known gap on Windows, not fixed: Git also reads a file named ".GitIgnore" there, and this class does not.
        var folders = trackedPaths
            .Where(static path => Path.GetFileName(path.AsSpan()) is IgnoreFiles.FileName)
            .Select(static path => path.Parent)
            .Distinct()
            .Order(GitPath.Ordinal);

        return new DroppedIgnoreRules(
        [
            .. folders.SelectMany(folder => files.RulesOf(folder).Select(rule => rule.MovedToRootFrom(folder))),
        ]);
    }

    /// <summary>
    /// Adds rules in the memory of the open <paramref name="repository"/> only, so that libgit2 answers as Git does.
    /// <list type="bullet">
    /// <item>Every rule again, from the first <c>!</c> rule on. The dropped rules alone are not enough: a rule in
    /// memory beats every file, so a later or deeper rule that ignores the path again would lose. The rules before the
    /// first <c>!</c> need nothing, because libgit2 asks the files when no rule in memory matches.</item>
    /// <item>With a misread rule, first a <c>!</c> rule for what libgit2 takes for ignored by it, and then every rule
    /// but the misread ones. In memory a misread rule would be misread too, and could swallow the one after it.</item>
    /// </list>
    /// Known gap, not fixed: the <c>!</c> rule for a misread one also beats <c>.git/info/exclude</c> and the file
    /// <c>core.excludesFile</c> names. A path that such a file ignores by the same rule, typed right, then reads as not
    /// ignored.
    /// </summary>
    /// <param name="repository">
    /// The repository the rules were read from, or the same one opened again. The rules stay until it is closed, or
    /// until somebody resets them, as <see cref="GitAssert.RunAll()"/> does after each check.
    /// </param>
    public void GiveBack(Repository repository)
    {
        var rules = HasMisreadRule
            ? _rules
                .Where(static rule => rule is { IsMisread: true, IsNegated: false, Pattern.Length: > 0 })
                .Select(static rule => rule with { IsNegated = true })
                .Concat(_rules.Where(static rule => !rule.IsMisread))
            : _rules.SkipWhile(static rule => !rule.IsNegated);

        string[] lines = [.. rules.SelectMany(LinesInMemory)];
        if (lines.Length > 0)
        {
            repository.Ignore.AddTemporaryRules(lines);
        }
    }

    /// <summary>
    /// Whether a <c>!</c> rule may bring <paramref name="path"/> back, by the last name in it: <c>!/tools/bin/</c>
    /// matches nothing that is not called <c>bin</c>. It can say yes too often, but never no by mistake. So a caller
    /// with thousands of ignored paths asks libgit2, which takes about 0.15 ms each time, only about a few.
    /// </summary>
    public bool MayBringBack(ReadOnlySpan<char> path)
    {
        return _negatedNames.GetAlternateLookup<ReadOnlySpan<char>>().Contains(LastName(path));
    }

    /// <summary>
    /// The last name in the pattern of a rule or in a path, without what a rule may write differently: the backslashes
    /// that make a character plain, and the spaces at the end.
    /// </summary>
    private static ReadOnlySpan<char> LastName(ReadOnlySpan<char> patternOrPath)
    {
        var trimmed = patternOrPath.TrimEnd(" /");
        var name = trimmed[(trimmed.LastIndexOf('/') + 1)..];
        return name.Contains('\\') ? name.ToString().Replace(@"\", string.Empty, StringComparison.Ordinal) : name;
    }

    /// <summary>
    /// The lines that give a rule back. libgit2 keeps a <c>!</c> rule that negates the rule right before it, so such a
    /// rule comes with one. That one decides nothing, because the last match wins and both match the same paths.
    /// </summary>
    private static string[] LinesInMemory(IgnoreRule rule)
    {
        return rule.IsNegated ? [rule.Pattern, $"!{rule.Pattern}"] : [rule.Pattern];
    }
}
