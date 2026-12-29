using System.Globalization;
using System.Text;

using GitAssertions.Findings;
using GitAssertions.Fixes;

namespace GitAssertions.FailureMessages;

/// <summary>
/// How a path is printed for a reader in the message of a failing check: in the list of files, and in the note about
/// the paths that no command takes. It stays on one line there, and nothing in a file name can act on the terminal that
/// shows the message. A path inside a fix command is written by <see cref="CommandPath"/> instead.
/// </summary>
internal static class PrintedPath
{
    /// <summary>
    /// The longest path that is printed whole. A longer path is shortened to <see cref="ShortenedHeadLength"/>
    /// characters, three dots, and <see cref="ShortenedTailLength"/> characters. It is the longest path a command
    /// takes, so a path in a command is always whole in the list above it too.
    /// </summary>
    private const int LongestWholePath = CommandPath.LongestPath;

    private const int ShortenedHeadLength = 100;

    private const int ShortenedTailLength = 60;

    private const char Backslash = '\\';

    /// <summary>
    /// The path as printed: shortened when longer than <see cref="LongestWholePath"/>, then escaped. A backslash
    /// becomes two. A control or format character becomes <c>\n</c>, <c>\r</c>, <c>\t</c>, or <c>\u{XXXX}</c> with its
    /// hex code point. So one path stays on one line, and no escape sequence reaches a terminal. The shortening comes
    /// first, so it never cuts an escape in two.
    /// </summary>
    public static string Format(GitPath path)
    {
        var shown = path.Length > LongestWholePath ? Shorten(path.Value) : path.Value;
        var text = new StringBuilder(shown.Length);
        foreach (var rune in shown.AsSpan().EnumerateRunes())
        {
            AppendEscaped(text, rune);
        }

        return text.ToString();
    }

    /// <summary>
    /// The path of <paramref name="finding"/> as printed, or all of them when it has several:
    /// <c>Notes.txt and notes.txt</c>.
    /// </summary>
    public static string FormatAll(Finding finding)
    {
        return string.Join(" and ", finding.OtherPaths.Prepend(finding.Path).Select(Format));
    }

    private static string Shorten(string path)
    {
        var head = path.AsSpan(0, ShortenedHeadLength);
        var tail = path.AsSpan(path.Length - ShortenedTailLength);

        // The cut may fall inside a surrogate pair, a character outside the Basic Multilingual Plane such as an emoji;
        // the half that is left over would print as a broken character, so it goes.
        if (char.IsHighSurrogate(head[^1]))
        {
            head = head[..^1];
        }

        if (char.IsLowSurrogate(tail[0]))
        {
            tail = tail[1..];
        }

        return string.Concat(head, "...", tail);
    }

    private static void AppendEscaped(StringBuilder text, Rune rune)
    {
        // Written by code point, never as a line-break literal: these are the characters being escaped.
        const int lineFeed = 0x0A;
        const int carriageReturn = 0x0D;
        const int tab = 0x09;

        switch (rune.Value)
        {
            case Backslash:
                text.Append(Backslash).Append(Backslash);
                break;
            case lineFeed:
                text.Append(Backslash).Append('n');
                break;
            case carriageReturn:
                text.Append(Backslash).Append('r');
                break;
            case tab:
                text.Append(Backslash).Append('t');
                break;
            default:
                var category = Rune.GetUnicodeCategory(rune);
                if (category is UnicodeCategory.Control or UnicodeCategory.Format)
                {
                    text.Append(Backslash).Append("u{")
                        .Append(rune.Value.ToString("X4", CultureInfo.InvariantCulture)).Append('}');
                }
                else
                {
                    text.Append(rune);
                }

                break;
        }
    }
}
