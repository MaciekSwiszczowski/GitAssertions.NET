using GitAssertions.Findings;
using GitAssertions.Fixes;

namespace GitAssertions.FailureMessages;

/// <summary>
/// Prints the part of a failing check's message that says what to do, from <c>Fix:</c> on. The check gives the steps
/// (<see cref="FixStep"/>), and this class decides which of them are printed, and which paths go into a command:
/// <list type="bullet">
/// <item>A command takes the paths of the listed findings it is right for, which is every one unless the step says
/// otherwise (<see cref="FixStep.AppliesTo"/>).</item>
/// <item>A sentence is left out when it is right for none of the findings.</item>
/// <item>A note at the end names each path a command had to leave out, when there is one.</item>
/// </list>
/// <para>
/// A file name can come from outside the repository's commits, such as a download, an unpacked archive, or generated
/// output, and a person or an agent may paste a fix command into a shell. So:
/// </para>
/// <list type="bullet">
/// <item>A path goes into a command only when it is shell-safe, which means safe to paste into bash, PowerShell and cmd
/// (<see cref="CommandPath.IsShellSafe"/>).</item>
/// <item>In a command, a path starts with <c>:/</c>, so the command works in every folder of the repository
/// (<see cref="CommandPath.Format"/>). The exception is a command for the root, whose label says so
/// (<see cref="CommandPath.FormatForRoot"/>).</item>
/// <item>A command puts double quotes around a path with a space or a non-ASCII letter in it, because ordinary names
/// hold them too (<see cref="CommandPath.Format"/>).</item>
/// </list>
/// </summary>
internal static class FixBlocks
{
    /// <summary>
    /// The line above the paths that the commands left out. Known defect, not fixed: a path left out only because it is
    /// too long to be shell-safe gets this line too, although its characters may all be safe.
    /// </summary>
    private const string UnsafePathNote =
        "Not included in the commands above because the path contains characters that are unsafe in a shell; " +
        "handle it by hand:";

    /// <summary>The lines of the fix blocks and of the note, in the order of the message.</summary>
    /// <param name="listed">The findings that the message lists, in that order. Only these go into commands.</param>
    /// <param name="findings">Everything the check found.</param>
    /// <param name="fixes">The blocks, in the order of the message.</param>
    public static List<string> Format(
        Finding[] listed,
        IReadOnlyList<Finding> findings,
        IReadOnlyList<FixStep> fixes)
    {
        List<string> lines = [];
        AddFixes(lines, listed, findings, fixes);
        AddUnsafePathNote(lines, listed, fixes);
        return lines;
    }

    /// <summary>Adds the fix blocks, each a label and the commands under it, or only a sentence.</summary>
    private static void AddFixes(
        List<string> lines,
        Finding[] listed,
        IReadOnlyList<Finding> findings,
        IReadOnlyList<FixStep> fixes)
    {
        foreach (var fix in fixes)
        {
            if (fix.CommandsFor is not null)
            {
                string[] commands = [.. listed.SelectMany(fix.CommandsFor)];
                if (commands.Length > 0)
                {
                    lines.Add(fix.Label);
                    lines.AddRange(commands.Select(static command => FailureMessage.Indent + command));
                }

                continue;
            }

            if (!fix.TakesPaths)
            {
                // A sentence made for some kinds of finding is printed when any finding is of such a kind. All of them
                // count here, not only the 20 listed, because the sentence is about everything the check found.
                if (fix.AppliesToAny(findings))
                {
                    lines.Add(fix.Label);
                    if (fix.Command is not null)
                    {
                        lines.Add(FailureMessage.Indent + fix.Command);
                    }
                }

                continue;
            }

            // A command takes the paths of the listed findings it is right for, and of those only the shell-safe ones.
            // With none left it is not printed at all, label included: a label over no command would offer a fix that
            // does nothing.
            var commandPaths = string.Join(
                ' ',
                listed.Where(fix.AppliesTo)
                    .Select(static finding => finding.Path)
                    .Where(CommandPath.IsShellSafe)
                    .Select(CommandPath.Format));
            if (commandPaths.Length > 0)
            {
                lines.Add(fix.Label);
                lines.Add($"{FailureMessage.Indent}{fix.Command} -- {commandPaths}");
            }
        }
    }

    /// <summary>
    /// Adds the note after the commands, which names each path that a command would have taken if it were shell-safe.
    /// The path of a finding that no command is right for is not named, because the note says what is missing from the
    /// commands above.
    /// </summary>
    private static void AddUnsafePathNote(
        List<string> lines,
        IEnumerable<Finding> listed,
        IReadOnlyList<FixStep> fixes)
    {
        string[] unsafePaths =
        [
            .. listed
                .Where(finding => fixes.Any(fix =>
                    fix.CommandsFor is not null || (fix.TakesPaths && fix.AppliesTo(finding))))
                .Where(static finding => !finding.OtherPaths.Prepend(finding.Path).All(CommandPath.IsShellSafe))
                .Select(static finding => FailureMessage.Indent + PrintedPath.FormatAll(finding)),
        ];

        if (unsafePaths.Length > 0)
        {
            lines.Add(UnsafePathNote);
            lines.AddRange(unsafePaths);
        }
    }
}
