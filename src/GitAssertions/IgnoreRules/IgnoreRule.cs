using System.Buffers;
using System.Text;

namespace GitAssertions.IgnoreRules;

/// <summary>
/// One rule of a <c>.gitignore</c> file: <c>[Bb]in/</c>, or <c>!/tools/bin/</c>, which takes something back from an
/// earlier rule. A line of the file is not always a rule: it can be a comment, or empty (<see cref="Parse"/>).
/// <para>
/// <see cref="IgnoreFiles"/> reads the rules, for <see cref="DroppedIgnoreRules"/>, which repairs how libgit2 reads
/// them, and for <see cref="PossibleIgnoreRules"/>.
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
/// or <c>secrets/</c>, and empty when that matches nothing either. It is a part of
/// <see cref="MisreadIgnoreRuleWorkaround"/>.
/// </param>
internal sealed record IgnoreRule(string Pattern, bool IsNegated, bool IsMisread = false)
{
    /// <summary>The characters with a meaning of their own in a rule, which a folder's name can hold too.</summary>
    private static readonly SearchValues<char> SpecialCharacters = SearchValues.Create(@"\*?[");

    /// <summary>The rule in a line of the file; null for a comment, and for a line that matches nothing.</summary>
    public static IgnoreRule? Parse(ReadOnlySpan<char> line)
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
        if (MisreadIgnoreRuleWorkaround.ReadByLibGit2(pattern) is { } misread)
        {
            // Not null for an empty one: a "\" alone on its line still makes libgit2 lose the rule in the next line.
            return new IgnoreRule(MatchesNothing(misread) ? string.Empty : misread, isNegated, IsMisread: true);
        }

        return MatchesNothing(pattern) ? null : new IgnoreRule(pattern.ToString(), isNegated);
    }

    /// <summary>
    /// The same rule, written for the <c>.gitignore</c> in the root instead of the one in <paramref name="folder"/>. In
    /// <c>src/</c>, <c>/bin/</c> becomes <c>/src/bin/</c>, and <c>*.log</c> becomes <c>/src/**/*.log</c>. Only
    /// <see cref="DroppedIgnoreRules"/> needs it, a workaround for libgit2.
    /// </summary>
    public IgnoreRule MovedToRootFrom(GitPath folder)
    {
        if (Pattern.Length == 0)
        {
            return this;
        }

        // A slash before the end ties a rule to the folder of its file. Without one, it matches at any depth below it.
        var pattern = Pattern.AsSpan();
        var isTied = pattern.TrimEnd(' ')[..^1].Contains('/');
        var anyDepth = isTied ? string.Empty : "**/";
        var belowFolder = pattern.StartsWith('/') ? pattern[1..] : pattern;
        return this with { Pattern = $"/{Escape(folder)}{anyDepth}{belowFolder}" };
    }

    /// <summary>Whether the pattern is blank, or a slash alone.</summary>
    private static bool MatchesNothing(ReadOnlySpan<char> pattern)
    {
        return pattern.TrimEnd(' ') is "" or "/";
    }

    /// <summary>
    /// The folder as a pattern that matches only that name: <c>app/[id]/</c> gives <c>app/\[id]/</c>.
    /// </summary>
    private static string Escape(GitPath folder)
    {
        var pattern = new StringBuilder(folder.Length);
        foreach (var character in folder.AsSpan())
        {
            if (SpecialCharacters.Contains(character))
            {
                pattern.Append('\\');
            }

            pattern.Append(character);
        }

        return pattern.ToString();
    }
}
