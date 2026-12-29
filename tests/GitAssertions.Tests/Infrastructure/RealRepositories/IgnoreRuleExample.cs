using System.Text;
using System.Text.RegularExpressions;

namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// Makes up a path that an ignore rule matches, such as <c>Bin/any.dll</c> for the rule <c>[Bb]in/*.dll</c>.
/// <see cref="RandomRepositoryChanges"/> creates files at such paths, so that the rules of a real repository are tried.
/// </summary>
internal static partial class IgnoreRuleExample
{
    /// <summary>
    /// A path that <paramref name="pattern"/> matches, or null when the pattern is not understood or no file can have
    /// that path.
    /// </summary>
    /// <param name="pattern">The rule without its <c>!</c>, and without a slash at either end.</param>
    public static string? For(string pattern)
    {
        var name = new StringBuilder();
        for (var i = 0; i < pattern.Length; i++)
        {
            switch (pattern[i])
            {
                case '\\' when i + 1 < pattern.Length:
                    i++;
                    name.Append(pattern[i]);
                    break;

                case '*':
                    // "**" is one or more folders, and one name does for both.
                    i += i + 1 < pattern.Length && pattern[i + 1] == '*' ? 1 : 0;
                    name.Append("any");
                    break;

                case '?':
                    name.Append('q');
                    break;

                case '[':
                    var end = pattern.IndexOf(']', i + 1);
                    if (end < i + 2)
                    {
                        return null;
                    }

                    name.Append(pattern[i + 1] is '!' or '^' ? '_' : pattern[i + 1]);
                    i = end;
                    break;

                default:
                    name.Append(pattern[i]);
                    break;
            }
        }

        var path = name.ToString();
        return path.Split('/').Any(static part => CannotBeCreated().IsMatch(part)) ? null : path;
    }

    /// <summary>
    /// A part of a path that is empty, is <c>.git</c>, <c>.</c> or <c>..</c>, or that Windows refuses: a character it
    /// does not allow, a dot or a space at the end, or a reserved name such as <c>nul</c>, whatever its extension.
    /// </summary>
    [GeneratedRegex(
        """^$|^\.git$|[<>:"|\\]|[. ]$|^(con|prn|aux|nul|com\d|lpt\d)(\.|$)""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1_000)]
    private static partial Regex CannotBeCreated();
}
