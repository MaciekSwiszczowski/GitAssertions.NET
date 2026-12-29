namespace GitAssertions.WorkingTree;

/// <summary>
/// One rule of a <c>.gitignore</c> file: <c>[Bb]in/</c>, or <c>!/tools/bin/</c>, which takes something back from an
/// earlier rule. A line of the file is not always a rule: it can be a comment, or empty (<see cref="Parse"/>).
/// <para>
/// Only <see cref="DroppedIgnoreRules"/> uses it, to repair how libgit2 reads such files. Delete the two together.
/// </para>
/// </summary>
/// <param name="Pattern">
/// What the rule matches, without the <c>!</c>. Spaces at the end are still there. Git leaves them out, and so does
/// libgit2, which also knows when a backslash keeps one.
/// </param>
/// <param name="IsNegated">Whether the rule starts with <c>!</c>.</param>
internal sealed record IgnoreRule(string Pattern, bool IsNegated)
{
    /// <summary>The characters with a meaning of their own in a rule, which a folder's name can hold too.</summary>
    private const string SpecialCharacters = @"\*?[";

    private string PatternWithoutSpaces => Pattern.TrimEnd(' ');

    /// <summary>The rule in a line of the file; null for a comment, and for a line that matches nothing.</summary>
    public static IgnoreRule? Parse(string line)
    {
        // A file saved as UTF-16 has a NUL in every line. Git reads no rule from it, and in memory a NUL would end the
        // rules of every file after this one.
        if (line.StartsWith('#') || line.Contains('\0'))
        {
            return null;
        }

        // Never trim the start of the line. To Git a space or a tab there is part of the name, so " !/tools/bin/" is no
        // "!" rule, and bringing the folder back would hide that Git still ignores it.
        var isNegated = line.StartsWith('!');
        var rule = new IgnoreRule(isNegated ? line[1..] : line, isNegated);
        return rule.PatternWithoutSpaces is "" or "/" ? null : rule;
    }

    /// <summary>
    /// The same rule, written for the <c>.gitignore</c> in the root instead of the one in <paramref name="folder"/>. In
    /// <c>src/</c>, <c>/bin/</c> becomes <c>/src/bin/</c>, and <c>*.log</c> becomes <c>/src/**/*.log</c>.
    /// </summary>
    public IgnoreRule MovedToRootFrom(GitPath folder)
    {
        // A slash before the end ties a rule to the folder of its file. Without one, it matches at any depth below it.
        var isTied = PatternWithoutSpaces.AsSpan()[..^1].Contains('/');
        var belowFolder = isTied ? Pattern[(Pattern.StartsWith('/') ? 1 : 0)..] : $"**/{Pattern}";
        return this with { Pattern = $"/{Escape(folder)}{belowFolder}" };
    }

    /// <summary>
    /// The folder as a pattern that matches only that name: <c>app/[id]/</c> gives <c>app/\[id]/</c>.
    /// </summary>
    private static string Escape(GitPath folder)
    {
        return string.Concat(folder.Value.Select(static character =>
            SpecialCharacters.Contains(character, StringComparison.Ordinal) ? $@"\{character}" : $"{character}"));
    }
}
