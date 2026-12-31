namespace GitAssertions.IgnoreRules;

/// <summary>
/// Knows the typing errors at the end of an ignore rule that make it match nothing in Git, while libgit2, the library
/// that reads the rules for the checks, reads another rule from it: <c>secrets\</c> instead of <c>secrets/</c>, or
/// <c>secrets/</c> and a tab. <see cref="IgnoreRule.Parse"/> asks it about each rule of a <c>.gitignore</c> file.
/// <para>
/// Workaround (LibGit2_MisreadsRuleWithTypingError): once libgit2 reads these rules as Git does, delete this class and
/// <see cref="IgnoreRule.IsMisread"/>, with what <see cref="DroppedIgnoreRules"/> does for such a rule.
/// </para>
/// </summary>
/// <remarks>
/// To Git, a tab, a vertical tab and a form feed are part of the name. Known gap on Linux, not fixed: a file whose name
/// holds one there is not taken for ignored.
/// </remarks>
internal static class MisreadIgnoreRuleWorkaround
{
    /// <summary>
    /// What libgit2 reads from a <paramref name="pattern"/> that matches nothing in Git; null when both read the same.
    /// A backslash makes the character after it plain, so one with nothing after it is an error, and <c>secrets\\</c>
    /// is not.
    /// <list type="bullet">
    /// <item>A backslash at the end, or before a slash at the end: libgit2 leaves it out.</item>
    /// <item>A tab at the end: libgit2 leaves it out, as both do with a space.</item>
    /// <item>A vertical tab or a form feed anywhere: libgit2 ends the rule there.</item>
    /// </list>
    /// </summary>
    /// <param name="pattern">The rule as the file has it, without the <c>!</c> and without the line break.</param>
    public static string? ReadByLibGit2(ReadOnlySpan<char> pattern)
    {
        // Where the spaces and tabs at the end start.
        var end = 0;
        for (var index = 0; index < pattern.Length; index++)
        {
            switch (pattern[index])
            {
                case '\\':
                    var rest = pattern[(index + 1)..];
                    if (rest.IsEmpty || rest.TrimEnd(' ') is "/")
                    {
                        return string.Concat(pattern[..index], rest);
                    }

                    // The character after it is plain, a space or a tab too.
                    index++;
                    end = index + 1;
                    break;

                case '\v' or '\f':
                    return pattern[..index].ToString();

                case ' ' or '\t':
                    break;

                default:
                    end = index + 1;
                    break;
            }
        }

        // A line of nothing but spaces and tabs is no rule to libgit2.
        return end > 0 && pattern[end..].Contains('\t') ? pattern[..end].ToString() : null;
    }
}
