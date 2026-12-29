namespace GitAssertions.WorkingTree;

/// <summary>
/// One rule of a <c>.gitignore</c> file: <c>[Bb]in/</c>, or <c>!/tools/bin/</c>, which takes something back from an
/// earlier rule. A line of the file is not always a rule: it can be a comment, or empty (<see cref="Parse"/>).
/// <para>
/// Only <see cref="DroppedIgnoreRules"/> uses it, to repair how libgit2 reads such files. Delete the two together, and
/// <see cref="MistypedPattern"/> with them.
/// </para>
/// </summary>
/// <param name="Pattern">
/// What the rule matches, without the <c>!</c>. Spaces at the end are still there. Git leaves them out, and so does
/// libgit2, which also knows when a backslash keeps one.
/// </param>
/// <param name="IsNegated">Whether the rule starts with <c>!</c>.</param>
/// <param name="IsMisread">
/// Whether the rule has a typing error that makes it match nothing in Git, while libgit2 reads another rule from it:
/// <c>secrets\</c>, or <c>secrets/</c> and a tab. <paramref name="Pattern"/> is then what libgit2 reads, <c>secrets</c>
/// or <c>secrets/</c>, and empty when that matches nothing either.
/// </param>
internal sealed record IgnoreRule(string Pattern, bool IsNegated, bool IsMisread = false)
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
        var pattern = isNegated ? line[1..] : line;
        if (MistypedPattern.ReadByLibGit2(pattern) is { } misread)
        {
            // Not null for an empty one: a "\" alone on its line still makes libgit2 lose the rule in the next line.
            return new IgnoreRule(misread.TrimEnd(' ') is "/" ? string.Empty : misread, isNegated, IsMisread: true);
        }

        var rule = new IgnoreRule(pattern, isNegated);
        return rule.PatternWithoutSpaces is "" or "/" ? null : rule;
    }

    /// <summary>
    /// The same rule, written for the <c>.gitignore</c> in the root instead of the one in <paramref name="folder"/>. In
    /// <c>src/</c>, <c>/bin/</c> becomes <c>/src/bin/</c>, and <c>*.log</c> becomes <c>/src/**/*.log</c>.
    /// </summary>
    public IgnoreRule MovedToRootFrom(GitPath folder)
    {
        if (Pattern.Length == 0)
        {
            return this;
        }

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
