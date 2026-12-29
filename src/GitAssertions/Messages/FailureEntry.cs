using System.Globalization;

using GitAssertions.Fixes;

namespace GitAssertions.Messages;

/// <summary>
/// One entry of a failure message, which is its line about one file or folder, such as <c>modified: readme.txt</c>. A
/// check reports the path, with the kind of change in front when it has one. <see cref="FailureMessage"/> prints it as
/// <c>kind: path</c>, or as the bare path without a kind, and a folder as <c>folder/ (n files)</c>. The path also goes
/// into the commands that the message offers as a fix, such as <c>git add</c>, when they take paths.
/// The entry holds the raw path. <see cref="FailureMessage"/> escapes and shortens it when it prints it, and leaves it
/// out of the commands when it is not safe to paste into a shell.
/// </summary>
internal sealed class FailureEntry
{
    private FailureEntry(
        EntryKind? kind,
        GitPath entryPath,
        string? detail = null,
        IReadOnlyList<GitPath>? otherPaths = null)
    {
        Kind = kind;
        EntryPath = entryPath;
        Detail = detail;
        OtherPaths = otherPaths ?? [];
    }

    /// <summary>The kind of change, such as <c>modified</c>, or null for a check that reports only one kind.</summary>
    public EntryKind? Kind { get; }

    /// <summary>The path the entry names, relative to the repository root.</summary>
    public GitPath EntryPath { get; }

    /// <summary>
    /// The other paths of an entry about names that belong together, printed after the first one:
    /// <c>Notes.txt and notes.txt</c>. Empty for every other entry.
    /// </summary>
    public IReadOnlyList<GitPath> OtherPaths { get; }

    /// <summary>The path as a message shows it outside a command, or all of them when the entry has several.</summary>
    public string PrintedPaths => string.Join(" and ", OtherPaths.Prepend(EntryPath).Select(PrintedPath.Format));

    /// <summary>
    /// The text printed after the path for an entry that stands for several files, such as <c>(12 files)</c> after
    /// <c>bin/</c>; null prints the path alone. The commands still take <see cref="EntryPath"/> only.
    /// </summary>
    public string? Detail { get; }

    /// <summary>An entry that is only a path, for a check with one kind of finding (an untracked file).</summary>
    public static FailureEntry Path(GitPath path)
    {
        return new FailureEntry(kind: null, path);
    }

    /// <summary>A path changed in the way <paramref name="kind"/> names: <c>modified: readme.txt</c>.</summary>
    public static FailureEntry Change(EntryKind kind, GitPath path)
    {
        return new FailureEntry(kind, path);
    }

    /// <summary>
    /// Two or more paths that are one finding together, printed <c>Notes.txt and notes.txt</c>. A command that takes
    /// the paths of the entries would get only the first, so the fix is a <see cref="FixStep.WithCommandsFor"/>.
    /// </summary>
    public static FailureEntry Names(IReadOnlyList<GitPath> paths)
    {
        return new FailureEntry(kind: null, paths[0], otherPaths: [.. paths.Skip(1)]);
    }

    /// <summary>
    /// A folder that stands for <paramref name="fileCount"/> files, printed <c>bin/ (12 files)</c> or
    /// <c>bin/ (1 file)</c>. <paramref name="folder"/> ends with a slash, and is the only path the commands take, so
    /// one command covers everything the count includes.
    /// </summary>
    public static FailureEntry Folder(GitPath folder, int fileCount)
    {
        var files = fileCount == 1 ? "1 file" : string.Create(CultureInfo.InvariantCulture, $"{fileCount} files");
        return new FailureEntry(kind: null, folder, $"({files})");
    }
}
