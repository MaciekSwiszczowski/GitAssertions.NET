using System.Text;

namespace GitAssertions.IgnoreRules;

/// <summary>
/// The part of an ignore rule between two slashes, which is matched with one name of a path: <c>[Bb]in</c>, or
/// <c>*.log</c>. Only <see cref="PossibleIgnoreRules"/> uses it, to tell without libgit2 that a rule cannot match a
/// file.
/// <para>
/// It answers two questions, because it does not know every detail of Git's wildcards. <see cref="MayMatch"/> can say
/// yes by mistake, but never no. <see cref="Matches"/> can say no by mistake, but never yes. For a plain name both are
/// right.
/// </para>
/// </summary>
internal sealed class IgnoreRulePart
{
    /// <summary>What a <c>?</c> stands for, and a bracket that is not only a list of characters.</summary>
    private const string AnyCharacter = "";

    /// <summary>
    /// The part, one element after the other: null for a <c>*</c>, <see cref="AnyCharacter"/>, or the characters of
    /// which the name has one here. For a plain character that is one, and for <c>[Bb]</c> two.
    /// </summary>
    private readonly string?[] _elements;

    /// <summary>
    /// Whether an element stands for one character of several. Git counts bytes there, and <c>é</c> has two of them.
    /// </summary>
    private readonly bool _hasChoice;

    /// <summary>Whether this class knows for each name whether Git matches it, as long as the case is the same.</summary>
    private readonly bool _isExact;

    private IgnoreRulePart(string?[] elements, bool hasChoice, bool isExact, bool hasOddBracket)
    {
        _elements = elements;
        _hasChoice = hasChoice;
        _isExact = isExact;
        HasOddBracket = hasOddBracket;
        IsAnyDepth = elements.Length > 1 && elements.All(static element => element is null);
    }

    /// <summary>
    /// Whether it is <c>**</c>, which stands for any number of folders in a rule that has a slash, and for none too.
    /// </summary>
    public bool IsAnyDepth { get; }

    /// <summary>
    /// Whether it has a bracket that this class does not read to its end, such as <c>[[:alpha:]]</c> or one that is
    /// never closed. In a rule with a slash, that slash may be a part of the bracket.
    /// </summary>
    public bool HasOddBracket { get; }

    /// <summary>Reads the part from <paramref name="text"/>, which has no slash.</summary>
    public static IgnoreRulePart Parse(ReadOnlySpan<char> text)
    {
        List<string?> elements = [];
        var hasChoice = false;
        var isExact = true;
        for (var index = 0; index < text.Length; index++)
        {
            switch (text[index])
            {
                case '*':
                    elements.Add(null);
                    break;

                case '?':
                    elements.Add(AnyCharacter);
                    hasChoice = true;
                    break;

                case '[':
                    hasChoice = true;
                    var length = LengthOfBracket(text[index..]);
                    if (length == 0)
                    {
                        // Whatever follows, a "*" matches it too.
                        elements.Add(null);
                        return new IgnoreRulePart([.. elements], hasChoice, isExact: false, hasOddBracket: true);
                    }

                    var characters = text.Slice(index + 1, length - 2);
                    var isList = !characters.ContainsAny('-', '!', '^');
                    elements.Add(isList ? characters.ToString() : AnyCharacter);
                    isExact &= isList && !HasLoneCapital(characters);
                    index += length - 1;
                    break;

                // A backslash makes the next character plain. With nothing after it, it stood before a slash.
                case '\\' when index + 1 < text.Length:
                    index++;
                    elements.Add(text[index].ToString());
                    isExact &= !HasLoneCapital(text.Slice(index, 1));
                    break;

                case '\\':
                    break;

                default:
                    elements.Add(text[index].ToString());
                    break;
            }
        }

        return new IgnoreRulePart([.. elements], hasChoice, isExact, hasOddBracket: false);
    }

    /// <summary>
    /// Whether the part may match <paramref name="name"/>. Letter case never counts here, although it does in some
    /// repositories.
    /// </summary>
    public bool MayMatch(ReadOnlySpan<char> name)
    {
        return IsMatch(name, ignoresCase: true) || (_hasChoice && !Ascii.IsValid(name));
    }

    /// <summary>Whether the part matches <paramref name="name"/> for sure, in every repository.</summary>
    public bool Matches(ReadOnlySpan<char> name)
    {
        return _isExact && IsMatch(name, ignoresCase: false) && (!_hasChoice || Ascii.IsValid(name));
    }

    /// <summary>
    /// Whether there is a capital letter without its small one. Where Git ignores case, it makes the name small, but not
    /// a letter in a bracket or after a backslash. So <c>[B]in</c> and <c>\Bin</c> match no name there, not even
    /// <c>Bin</c>.
    /// </summary>
    private static bool HasLoneCapital(ReadOnlySpan<char> characters)
    {
        foreach (var character in characters)
        {
            if (char.IsAsciiLetterUpper(character) && !characters.Contains(char.ToLowerInvariant(character)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The length of the bracket at the start of <paramref name="text"/>, or 0 when it is not a simple one: one with a
    /// backslash or another bracket in it, one that starts with a closing bracket, or one that is never closed.
    /// </summary>
    private static int LengthOfBracket(ReadOnlySpan<char> text)
    {
        var characters = text[1..].TrimStart("!^");
        var length = characters.IndexOfAny(@"[]\");
        return length > 0 && characters[length] == ']' ? text.Length - characters.Length + length + 1 : 0;
    }

    /// <summary>
    /// Goes through the name and the elements together. When an element does not fit, the last <c>*</c> takes one
    /// character more, and the elements after it are tried again.
    /// </summary>
    private bool IsMatch(ReadOnlySpan<char> name, bool ignoresCase)
    {
        // Most rules end in plain text, and most names in another, so this answers nearly every question at once.
        if (_elements.Length > 0 && !name.IsEmpty && _elements[^1] is { } last && !Fits(last, name[^1], ignoresCase))
        {
            return false;
        }

        var element = 0;
        var index = 0;
        var afterStar = -1;
        var starEnd = 0;
        while (index < name.Length)
        {
            if (element < _elements.Length && _elements[element] is null)
            {
                element++;
                afterStar = element;
                starEnd = index;
            }
            else if (element < _elements.Length && Fits(_elements[element]!, name[index], ignoresCase))
            {
                element++;
                index++;
            }
            else if (afterStar >= 0)
            {
                element = afterStar;
                starEnd++;
                index = starEnd;
            }
            else
            {
                return false;
            }
        }

        return _elements.AsSpan(element).IndexOfAnyExcept([null]) < 0;
    }

    private static bool Fits(string choices, char character, bool ignoresCase)
    {
        if (choices.Length == 0)
        {
            return true;
        }

        foreach (var choice in choices)
        {
            if (choice == character
                || (ignoresCase && char.ToUpperInvariant(choice) == char.ToUpperInvariant(character)))
            {
                return true;
            }
        }

        return false;
    }
}
