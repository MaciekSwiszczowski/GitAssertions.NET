using System.Globalization;
using System.Text;

namespace GitAssertions.Messages;

/// <summary>
/// Prints the message of a failing check, so that every check reads the same way. Its parts, in this order:
/// <list type="number">
/// <item>The rule line.</item>
/// <item>The entries, sorted ordinally by their whole line as printed, at most <see cref="ListedEntryLimit"/> of
/// them.</item>
/// <item>The fix blocks. A command takes the paths of the listed entries it is right for, which is every one unless the
/// step says otherwise (<see cref="FixStep.AppliesTo"/>). A sentence is left out when it is right for none of the
/// entries.</item>
/// <item>A note that names each path a command had to leave out, when there is one.</item>
/// </list>
/// Lines are joined by <see cref="LineBreak.Lf"/>, with no line break at the end. A message is cut at
/// <see cref="MessageLimit"/> characters. The format is defined, with examples, in docs/specification.md (Common
/// format).
/// <para>
/// Paths are the only untrusted input; the rest of a message is fixed text. A file name can come from outside the
/// repository's commits, such as a download, an unpacked archive, or generated output, and a person or an agent may
/// paste a fix command into a shell. So:
/// </para>
/// <list type="bullet">
/// <item>A path goes into a command only when it is shell-safe, which means safe to paste into bash, PowerShell and cmd
/// (<see cref="CommandPath.IsShellSafe"/>).</item>
/// <item>In a command, a path starts with <c>:/</c>, so the command works in every folder of the repository
/// (<see cref="CommandPath.Format"/>).</item>
/// <item>A command puts double quotes around a path with a space or a non-ASCII letter in it, because ordinary names
/// hold them too (<see cref="CommandPath.Format"/>).</item>
/// <item>Outside a command, a long path is shortened, and control and format characters are escaped
/// (<see cref="Display"/>).</item>
/// </list>
/// </summary>
internal static class FailureMessage
{
    /// <summary>
    /// The most entries one message lists. The rest are counted in one line, and <see cref="CheckResult.Files"/> keeps
    /// them all.
    /// </summary>
    private const int ListedEntryLimit = 20;

    /// <summary>The most characters one message holds, <see cref="TruncationLine"/> included.</summary>
    private const int MessageLimit = 16_000;

    /// <summary>
    /// The longest path an entry prints whole. A longer path is shortened to
    /// <see cref="ShortenedHeadLength"/> characters, three dots, and <see cref="ShortenedTailLength"/> characters.
    /// </summary>
    private const int LongestWholePath = 200;

    private const int ShortenedHeadLength = 100;

    private const int ShortenedTailLength = 60;

    private const string Indent = "  ";

    private const string TruncationLine = Indent + "...message truncated.";

    /// <summary>
    /// The line above the paths that the commands left out. Known defect, not fixed: a path left out only because it is
    /// too long to be shell-safe gets this line too, although its characters may all be safe.
    /// </summary>
    private const string UnsafePathNote =
        "Not included in the commands above because the path contains characters that are unsafe in a shell; " +
        "handle it by hand:";

    private const char Backslash = '\\';

    public static string Format(
        string rule,
        string summary,
        IReadOnlyList<FailureEntry> entries,
        IReadOnlyList<FixStep> fixes)
    {
        // Sorted by the whole line as printed, kind first, so the entries of one kind stay together. The commands take
        // the paths in this same order. Two entries print alike only when both paths are so long that they are
        // shortened to the same text. No command takes such a path, so their order cannot be seen.
        (string Line, FailureEntry Entry)[] listed =
        [
            .. entries
                .Select(static entry => (Line: EntryLine(entry), Entry: entry))
                .OrderBy(static entry => entry.Line, StringComparer.Ordinal)
                .Take(ListedEntryLimit),
        ];

        List<string> lines = [$"{rule}: {summary}"];
        lines.AddRange(listed.Select(static entry => Indent + entry.Line));

        var unlisted = entries.Count - listed.Length;
        if (unlisted > 0)
        {
            lines.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{Indent}...and {unlisted} more. Run the check again after fixing these."));
        }

        foreach (var fix in fixes)
        {
            if (!fix.TakesPaths)
            {
                // A sentence made for some kinds of entry is printed when any entry is of such a kind. All entries
                // count here, not only the 20 listed, because the sentence is about everything the check found.
                if (fix.AppliesToAny(entries))
                {
                    lines.Add(fix.Label);
                    if (fix.Command is not null)
                    {
                        lines.Add(Indent + fix.Command);
                    }
                }

                continue;
            }

            // A command takes the paths of the listed entries it is right for, and of those only the shell-safe ones.
            // With none left it is not printed at all, label included: a label over no command would offer a fix that
            // does nothing.
            var commandPaths = string.Join(
                ' ',
                listed.Where(entry => fix.AppliesTo(entry.Entry))
                    .Select(static entry => entry.Entry.EntryPath)
                    .Where(CommandPath.IsShellSafe)
                    .Select(CommandPath.Format));
            if (commandPaths.Length > 0)
            {
                lines.Add(fix.Label);
                lines.Add($"{Indent}{fix.Command} -- {commandPaths}");
            }
        }

        AddUnsafePathNote(lines, listed.Select(static entry => entry.Entry), fixes);
        return Limit(lines);
    }

    /// <summary>
    /// Adds the note after the commands, which names each path that a command would have taken if it were shell-safe.
    /// The path of an entry that no command is right for is not named, because the note says what is missing from the
    /// commands above.
    /// </summary>
    private static void AddUnsafePathNote(
        List<string> lines,
        IEnumerable<FailureEntry> listed,
        IReadOnlyList<FixStep> fixes)
    {
        string[] unsafePaths =
        [
            .. listed
                .Where(entry => fixes.Any(fix => fix.TakesPaths && fix.AppliesTo(entry)))
                .Select(static entry => entry.EntryPath)
                .Where(static path => !CommandPath.IsShellSafe(path))
                .Select(static path => Indent + Display(path)),
        ];

        if (unsafePaths.Length > 0)
        {
            lines.Add(UnsafePathNote);
            lines.AddRange(unsafePaths);
        }
    }

    /// <summary>
    /// The lines joined, or, when that is more than <see cref="MessageLimit"/> characters, the lines that fit followed
    /// by <see cref="TruncationLine"/>. The marker counts toward the limit, so a line that would fit without it is
    /// dropped when it would push the marker over.
    /// </summary>
    private static string Limit(List<string> lines)
    {
        var message = string.Join(LineBreak.Lf, lines);
        if (message.Length <= MessageLimit)
        {
            return message;
        }

        // Each kept line is followed by a line break, because the marker line comes after it, so a line costs its
        // length plus one break. The predicate keeps a running total, which is right because string.Join walks the
        // sequence exactly once.
        var room = MessageLimit - TruncationLine.Length;
        var used = 0;
        var kept = lines.TakeWhile(line => (used += line.Length + LineBreak.Lf.Length) <= room);
        return string.Join(LineBreak.Lf, kept.Append(TruncationLine));
    }

    /// <summary>
    /// The entry as printed: its kind, then its path shortened and escaped, then its detail, such as the file count of
    /// a folder.
    /// </summary>
    private static string EntryLine(FailureEntry entry)
    {
        var path = Display(entry.EntryPath);
        var line = entry.Detail is null ? path : $"{path} {entry.Detail}";
        return entry.Kind is null ? line : $"{entry.Kind}: {line}";
    }

    /// <summary>
    /// The path as printed outside a command: shortened when longer than <see cref="LongestWholePath"/>, then escaped.
    /// A backslash becomes two. A control or format character becomes <c>\n</c>, <c>\r</c>, <c>\t</c>, or
    /// <c>\u{XXXX}</c> with its hex code point. So one path stays on one line, and no escape sequence reaches a
    /// terminal. The shortening comes first, so it never cuts an escape in two.
    /// </summary>
    private static string Display(string path)
    {
        var shown = path.Length > LongestWholePath ? Shorten(path) : path;
        var text = new StringBuilder(shown.Length);
        foreach (var rune in shown.AsSpan().EnumerateRunes())
        {
            AppendEscaped(text, rune);
        }

        return text.ToString();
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
