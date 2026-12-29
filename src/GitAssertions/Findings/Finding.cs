namespace GitAssertions.Findings;

/// <summary>
/// One thing that a check found wrong: a file or a folder, such as the edited file <c>readme.txt</c>, or a few names
/// that belong together. It holds what was found, and no text. The message of the failing check prints each finding as
/// one line, called an entry, such as <c>modified: readme.txt</c>. The commands that the message offers as a fix, such
/// as <c>git add</c>, take the path from here too.
/// <para>
/// A path is held as Git has it. It is escaped and shortened only when the message prints it, and it is left out of the
/// commands when it is not safe to paste into a shell.
/// </para>
/// </summary>
internal sealed class Finding
{
    private Finding(
        FindingKind? kind,
        GitPath path,
        int? fileCount = null,
        IReadOnlyList<GitPath>? otherPaths = null)
    {
        Kind = kind;
        Path = path;
        FileCount = fileCount;
        OtherPaths = otherPaths ?? [];
    }

    /// <summary>
    /// What happened to the file, such as <see cref="FindingKind.Modified"/>, or null for a check that reports only one
    /// kind.
    /// </summary>
    public FindingKind? Kind { get; }

    /// <summary>The path of the file or the folder, or the first path of a finding about several names.</summary>
    public GitPath Path { get; }

    /// <summary>
    /// The other paths of a finding about names that belong together, such as <c>notes.txt</c> when <see cref="Path"/>
    /// is <c>Notes.txt</c>. Empty for every other finding.
    /// </summary>
    public IReadOnlyList<GitPath> OtherPaths { get; }

    /// <summary>How many files a folder stands for; null for a finding that is not about a whole folder.</summary>
    public int? FileCount { get; }

    /// <summary>A finding that is only a path, for a check that reports only one kind (an untracked file).</summary>
    public static Finding Of(GitPath path)
    {
        return new Finding(kind: null, path);
    }

    /// <summary>A file changed in the way <paramref name="kind"/> names.</summary>
    public static Finding Change(FindingKind kind, GitPath path)
    {
        return new Finding(kind, path);
    }

    /// <summary>
    /// Two or more paths that are one finding together, such as <c>Notes.txt</c> and <c>notes.txt</c>. A command that
    /// takes <see cref="Path"/> would get only the first, so the check has to write the commands for such a finding
    /// itself.
    /// </summary>
    public static Finding Names(IReadOnlyList<GitPath> paths)
    {
        return new Finding(kind: null, paths[0], otherPaths: [.. paths.Skip(1)]);
    }

    /// <summary>
    /// A folder that stands for <paramref name="fileCount"/> files. <paramref name="folder"/> ends with a slash, and is
    /// the only path the commands take, so one command covers everything the count includes.
    /// </summary>
    public static Finding Folder(GitPath folder, int fileCount)
    {
        return new Finding(kind: null, folder, fileCount);
    }
}
