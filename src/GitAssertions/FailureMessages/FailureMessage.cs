using System.Globalization;

using GitAssertions.Findings;
using GitAssertions.Fixes;

namespace GitAssertions.FailureMessages;

/// <summary>
/// Prints the message of a failing check, <see cref="CheckResult.Message"/>, which a test shows when it fails. It is
/// here, and not in the checks, so that every check reads the same way:
/// <code>
/// NoUnstagedChanges: 1 file has unstaged changes.
///   modified: readme.txt
/// Fix:
///   git add -- :/readme.txt
/// Or discard the changes, if they are not needed. [...]
/// </code>
/// Its parts, in this order:
/// <list type="number">
/// <item>The rule line.</item>
/// <item>The entries, one line for each <see cref="Finding"/>, sorted ordinally by their whole line as printed, at
/// most <see cref="ListedEntryLimit"/> of them.</item>
/// <item>The fix blocks, from <c>Fix:</c> on, and the note about paths that no command could take
/// (<see cref="FixBlocks"/>).</item>
/// </list>
/// Lines are joined by <see cref="LineBreak.Lf"/>, with no line break at the end. A message is cut at
/// <see cref="MessageLimit"/> characters. The format is defined, with examples, in docs/specification.md (Common
/// format).
/// <para>
/// Paths are the only untrusted input; the rest of a message is fixed text, except that a sentence may name a
/// shell-safe path (<see cref="NoTrackedIgnoredFilesFixes"/>). A file name can come from outside the repository's
/// commits, such as a download, an unpacked archive, or generated output. So a long path is shortened, and control and
/// format characters are escaped (<see cref="PrintedPath.Format"/>). Which paths go into a command is for
/// <see cref="FixBlocks"/> to say.
/// </para>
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

    /// <summary>What a line under the rule line, a label or a note starts with.</summary>
    public const string Indent = "  ";

    private const string TruncationLine = Indent + "...message truncated.";

    public static string Format(
        string rule,
        string summary,
        IReadOnlyList<Finding> findings,
        IReadOnlyList<FixStep> fixes)
    {
        // Sorted by the whole line as printed, kind first, so the entries of one kind stay together. The commands take
        // the paths in this same order. Two entries print alike only when both paths are so long that they are
        // shortened to the same text. No command takes such a path, so their order cannot be seen.
        (string Line, Finding Finding)[] listed =
        [
            .. findings
                .Select(static finding => (Line: EntryLine(finding), Finding: finding))
                .OrderBy(static entry => entry.Line, StringComparer.Ordinal)
                .Take(ListedEntryLimit),
        ];

        List<string> lines = [$"{rule}: {summary}"];
        lines.AddRange(listed.Select(static entry => Indent + entry.Line));

        var unlisted = findings.Count - listed.Length;
        if (unlisted > 0)
        {
            lines.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{Indent}...and {unlisted} more. Run the check again after fixing these."));
        }

        lines.AddRange(FixBlocks.Format([.. listed.Select(static entry => entry.Finding)], findings, fixes));
        return Limit(lines);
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
    /// The entry for <paramref name="finding"/>: its kind, then its path shortened and escaped, then the file count of
    /// a folder, as in <c>bin/ (12 files)</c>.
    /// </summary>
    private static string EntryLine(Finding finding)
    {
        var paths = PrintedPath.FormatAll(finding);
        var line = finding.FileCount is { } count ? $"{paths} ({FilesInWords(count)})" : paths;
        return finding.Kind is { } kind ? $"{InWords(kind)}: {line}" : line;
    }

    private static string FilesInWords(int count)
    {
        return count == 1 ? "1 file" : string.Create(CultureInfo.InvariantCulture, $"{count} files");
    }

    private static string InWords(FindingKind kind)
    {
        return kind switch
        {
            FindingKind.Modified => "modified",
            FindingKind.Deleted => "deleted",
            FindingKind.Conflicted => "conflicted",
            FindingKind.IntentToAdd => "new (intent to add)",

            // Stryker disable once String: every kind has its words, so nothing gets here.
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "This kind has no words yet."),
        };
    }
}
