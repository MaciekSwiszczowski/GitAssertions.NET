using GitAssertions.Findings;
using GitAssertions.WorkingTree;

namespace GitAssertions.Fixes;

/// <summary>
/// The advice in the message of a failing <see cref="GitAssert.NoNameClashes"/>, which found names that Git tracks and
/// that differ only in letter case. The reader of the message, a person or an agent, follows it; the library changes
/// nothing. Two files, a file and a folder, and two spellings of a folder each get advice of their own.
/// </summary>
/// <remarks>
/// The commands work on every system, also where the disk holds only one of the names:
/// <list type="bullet">
/// <item>They are for the root of the repository, because <c>git mv</c> takes no path that starts with
/// <c>:/</c>.</item>
/// <item><c>git mv</c> takes along whatever the disk holds, which on Windows may be the text of the other file. So
/// <c>git restore</c> writes both files again from the index. That throws away unstaged edits, and the message says
/// so.</item>
/// <item>Of a file and a folder, the folder is renamed. The first <c>git restore</c> puts it on the disk, in case the
/// file is there. Doing the same for the file could delete untracked files in the folder.</item>
/// </list>
/// </remarks>
internal static class NoNameClashesFixes
{
    /// <summary>
    /// Stands for a name that the reader chooses. It is always the last word of a command: bash, PowerShell and cmd
    /// then refuse a command that is pasted as it is. With a word after it, <c>&gt;</c> would overwrite that file.
    /// </summary>
    private const string NewName = "<new name>";

    private const string LosesEdits =
        "This throws away unstaged edits to both, so an agent may need a person to confirm it:";

    /// <summary>The blocks of the message after the list of what was found.</summary>
    /// <param name="clashes">Each finding of the check, with the clash it is about.</param>
    /// <param name="names">All tracked names, to find a file that can be moved.</param>
    public static IReadOnlyList<FixStep> For(
        IReadOnlyDictionary<Finding, NameClash> clashes,
        TrackedNames names)
    {
        return
        [
            FixStep.TextOnly("Windows, and macOS by default, take such names for one."),
            FixStep.WithCommandsFor(
                $"Fix for two files: rename one of them, in the root of the repository. {LosesEdits}",
                finding => RenameFile(clashes[finding])),
            FixStep.WithCommandsFor(
                $"Fix for a file and a folder: rename the folder, in the root of the repository. {LosesEdits}",
                finding => RenameFolder(clashes[finding])),
            FixStep.TextOnly(
                "Fix for two spellings of a folder: move the files of one to the other, one by one. " +
                "Create a missing subfolder first. Never move a file to a name that is taken there, in any letter " +
                "case: on Windows, Git replaces that file without a warning. Give it a new name instead.",
                finding => clashes[finding].Files.Count == 0),
            FixStep.WithCommandsFor(
                "For example, in the root of the repository:",
                finding => MoveOneFile(clashes[finding], names)),
        ];
    }

    private static string[] RenameFile(NameClash clash)
    {
        if (clash.Folders.Count > 0 || !IsShellSafe(clash))
        {
            return [];
        }

        return
        [
            $"git mv -- {CommandPath.FormatForRoot(clash.Files[0])} {NewName}",
            $"git restore -- {CommandPath.FormatForRoot(clash.Files[1])} {NewName}",
        ];
    }

    private static string[] RenameFolder(NameClash clash)
    {
        if (clash.Files.Count == 0 || clash.Folders.Count == 0 || !IsShellSafe(clash))
        {
            return [];
        }

        var folder = CommandPath.FormatForRoot(clash.Folders[0].WithoutSlash);
        return
        [
            $"git restore -- {folder}",
            $"git mv -- {folder} {NewName}",
            $"git restore -- {CommandPath.FormatForRoot(clash.Files[0])} {NewName}",
        ];
    }

    /// <summary>
    /// Moves one file to the spelling of the folder that holds the most files, or to the last one when they hold the
    /// same number. The file is one whose name is not taken there, and whose folder is there already. When there is no
    /// such file, there is no command.
    /// </summary>
    private static string[] MoveOneFile(NameClash clash, TrackedNames names)
    {
        if (clash.Files.Count > 0 || !IsShellSafe(clash))
        {
            return [];
        }

        GitPath[][] filesOfEachSpelling =
            [.. clash.Folders.Select(names.FilesBelow).OrderBy(static files => files.Length)];

        // Both spellings are of one length, so the first letters of a file below the target are the target.
        var target = filesOfEachSpelling[^1][0].Value[..clash.Folders[0].Length];
        return
        [
            .. filesOfEachSpelling.SkipLast(1)
                .SelectMany(static files => files)
                .Where(names.HasOneSpelling)
                .Where(CommandPath.IsShellSafe)
                .Select(file => (
                    File: file,
                    To: new GitPath(string.Concat(target, file.AsSpan()[target.Length..])).Parent))
                .Where(move => names.HasFolder(move.To))
                .Select(static move =>
                    $"git mv -- {CommandPath.FormatForRoot(move.File)} {CommandPath.FormatForRoot(move.To)}")
                .Take(1),
        ];
    }

    private static bool IsShellSafe(NameClash clash)
    {
        return clash.Names.All(CommandPath.IsShellSafe);
    }
}
