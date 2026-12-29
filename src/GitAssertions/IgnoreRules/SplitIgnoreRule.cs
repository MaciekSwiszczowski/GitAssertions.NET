namespace GitAssertions.IgnoreRules;

/// <summary>
/// An ignore rule, split at its slashes, so that it can be matched with a path one name after the other:
/// <c>/src/*/bin/</c> is <c>src</c>, <c>*</c> and <c>bin</c>. Only <see cref="PossibleIgnoreRules"/> uses it, which
/// goes down the folders of the tracked files.
/// <para>
/// It errs on one side only. A rule that ignores may match too much here. A <c>!</c> rule, which takes a file back, may
/// match too little. So what no rule ignores here, no rule ignores in Git.
/// </para>
/// </summary>
internal sealed class SplitIgnoreRule
{
    private readonly IgnoreRulePart[] _parts;

    private readonly bool _matchesFoldersOnly;

    private SplitIgnoreRule(IgnoreRulePart[] parts, bool isNegated, bool isTied, bool matchesFoldersOnly)
    {
        _parts = parts;
        _matchesFoldersOnly = matchesFoldersOnly;
        IsNegated = isNegated;
        IsTied = isTied;
    }

    /// <summary>Whether it is a <c>!</c> rule.</summary>
    public bool IsNegated { get; }

    /// <summary>
    /// Whether the rule starts at the folder of its file, because it has a slash before its end. Any other rule is one
    /// name, which counts at every depth below that folder.
    /// </summary>
    public bool IsTied { get; }

    /// <summary>
    /// Splits <paramref name="rule"/>. Null for one that cannot matter: it matches nothing, or it is a <c>!</c> rule
    /// that this class cannot read.
    /// </summary>
    public static SplitIgnoreRule? From(IgnoreRule rule)
    {
        var text = WithoutSpacesAtEnd(rule.Pattern);
        var matchesFoldersOnly = text.EndsWith('/');
        text = matchesFoldersOnly ? text[..^1] : text;
        var isTied = text.Contains('/');
        text = text.StartsWith('/') ? text[1..] : text;
        if (text.IsEmpty)
        {
            return null;
        }

        List<IgnoreRulePart> parts = [];
        foreach (var range in text.Split('/'))
        {
            var part = IgnoreRulePart.Parse(text[range]);

            // Two "**" in a row say no more than one, and would only be tried more often.
            if (!part.IsAnyDepth || parts.Count == 0 || !parts[^1].IsAnyDepth)
            {
                parts.Add(part);
            }
        }

        // The text may be split at a slash inside a bracket, such as "[!/]", so it can match anything.
        if (parts.Count > 1 && parts.Exists(static part => part.HasOddBracket))
        {
            return rule.IsNegated ? null : From(new IgnoreRule("*", IsNegated: false));
        }

        return new SplitIgnoreRule([.. parts], rule.IsNegated, isTied, matchesFoldersOnly);
    }

    /// <summary>Whether the rule matches the path that ends here with <paramref name="name"/>.</summary>
    /// <param name="position">
    /// Which part of the rule comes next, after the folders above have matched the ones before it.
    /// </param>
    /// <param name="name">The last name of the path, without a slash.</param>
    /// <param name="isFolder">Whether the path is a folder. A rule with a slash at its end matches no file.</param>
    public bool MatchesAt(int position, ReadOnlySpan<char> name, bool isFolder)
    {
        if (_matchesFoldersOnly && !isFolder)
        {
            return false;
        }

        var last = _parts.Length - 1;
        if (position < last && _parts[position].IsAnyDepth)
        {
            position++;
        }

        return position == last && Fits(position, name);
    }

    /// <summary>
    /// Goes one folder down, and adds the positions from which the rule can still match something below it. There can
    /// be two, because a <c>**</c> stands for the folder or for nothing.
    /// </summary>
    /// <param name="position">As in <see cref="MatchesAt"/>.</param>
    /// <param name="folderName">The name of the folder, without a slash.</param>
    /// <param name="next">Where the positions are added.</param>
    public void AddPositionsBelow(int position, ReadOnlySpan<char> folderName, List<int> next)
    {
        if (_parts[position].IsAnyDepth)
        {
            next.Add(position);
            position++;
        }

        if (position < _parts.Length - 1 && Fits(position, folderName))
        {
            next.Add(position + 1);
        }
    }

    private bool Fits(int position, ReadOnlySpan<char> name)
    {
        return IsNegated ? _parts[position].Matches(name) : _parts[position].MayMatch(name);
    }

    /// <summary>Git leaves out the spaces at the end of a rule, but not one that a backslash makes plain.</summary>
    private static ReadOnlySpan<char> WithoutSpacesAtEnd(ReadOnlySpan<char> pattern)
    {
        var end = 0;
        for (var index = 0; index < pattern.Length; index++)
        {
            if (pattern[index] == '\\')
            {
                index++;
            }
            else if (pattern[index] == ' ')
            {
                continue;
            }

            end = Math.Min(index + 1, pattern.Length);
        }

        return pattern[..end];
    }
}
