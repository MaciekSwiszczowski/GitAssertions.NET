using System.Globalization;

using GitAssertions.Messages;

using LibGit2Sharp;

namespace GitAssertions.Checks;

/// <summary>
/// The NoUnstagedChanges check: fails for every tracked file whose working-tree copy differs from the index, edited or
/// deleted. A file recorded with <c>git add -N</c> (intent to add) is listed as a kind of its own, and the sentence
/// about discarding changes is left out when it is the only kind.
/// </summary>
internal static class NoUnstagedChangesCheck
{
    private const string Rule = "NoUnstagedChanges";

    /// <summary>
    /// The kind of a file recorded with <c>git add -N</c>, which Git holds with no content: <c>git status</c> prints it
    /// as <c> A</c> and lists it as <c>new file</c>.
    /// </summary>
    private const string IntentToAddKind = "new (intent to add)";

    /// <summary>
    /// The id of a blob with no content, which is what the index holds for an intent-to-add file. Git defines it, so
    /// a read of the object database is not needed, and a large changed file is never loaded to learn its size.
    /// </summary>
    private static readonly ObjectId EmptyBlobId = new("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391");

    private static readonly IReadOnlyList<FixStep> Fixes =
    [
        FixStep.WithPaths("Fix:", "git add"),

        // Discarding edits cannot be undone, because Git never stored them. So it is said in words, last, and never
        // given as a command. It is left out when every entry is an intent-to-add file: the index holds such a file
        // with no content, so discarding would empty it, and it would stay unstaged.
        FixStep.TextOnly(
            "Or discard the changes, if they are not needed. Discarding cannot be undone, " +
            "so an agent may need a person to confirm it.",
            static entry => !string.Equals(entry.Kind, IntentToAddKind, StringComparison.Ordinal)),
    ];

    public static CheckResult Run(Repository repository)
    {
        FailureEntry[] entries =
        [
            .. repository.RetrieveStatus(CreateStatusOptions())
                .Select(entry => ToFailureEntry(repository, entry))
                .OfType<FailureEntry>(),
        ];

        if (entries.Length == 0)
        {
            return CheckResult.Healthy(Rule);
        }

        var summary = entries.Length == 1
            ? "1 file has unstaged changes."
            : string.Create(CultureInfo.InvariantCulture, $"{entries.Length} files have unstaged changes.");

        return CheckResult.Failing(Rule, summary, entries, Fixes, [.. entries.Select(static entry => entry.EntryPath)]);
    }

    /// <summary>
    /// The entry for an edit, a delete, or an intent-to-add file, and null for anything else this status reports:
    /// <list type="bullet">
    /// <item>a conflict, which <see cref="NoConflictsCheck"/> reports;</item>
    /// <item>a file replaced by one of another type, such as a symbolic link
    /// (<see cref="FileStatus.TypeChangeInWorkdir"/>). Known gap, not fixed: <c>git status</c> lists it, and no check
    /// does.</item>
    /// </list>
    /// </summary>
    private static FailureEntry? ToFailureEntry(Repository repository, StatusEntry entry)
    {
        var state = entry.State;
        if (state.HasFlag(FileStatus.ModifiedInWorkdir))
        {
            var kind = IsIntentToAdd(repository, entry.FilePath) ? IntentToAddKind : "modified";
            return FailureEntry.Change(kind, entry.FilePath);
        }

        return state.HasFlag(FileStatus.DeletedFromWorkdir) ? FailureEntry.Change("deleted", entry.FilePath) : null;
    }

    /// <summary>
    /// True for a file in the state <c>git add -N</c> leaves, which LibGit2Sharp does not expose as a flag: the index
    /// holds the empty blob, and HEAD holds no such file. The caller has already found the file changed in the working
    /// tree.
    /// <list type="bullet">
    /// <item>An empty file recorded with <c>git add -N</c> and left empty is not found: it matches the index, and no
    /// content can be lost.</item>
    /// <item>An empty file staged with a plain <c>git add</c> and written afterwards is in the same state, and gets the
    /// same answer.</item>
    /// <item>A file HEAD holds is a plain edit, even when the index holds it empty: discarding the edit brings back the
    /// staged version, and nothing stays unstaged.</item>
    /// </list>
    /// </summary>
    private static bool IsIntentToAdd(Repository repository, string path)
    {
        // The empty blob first: it is one comparison, and the HEAD lookup is only for the rare file that passes it.
        // The index holds the path, because the status reported it as changed in the working tree.
        return repository.Index[path]?.Id == EmptyBlobId && repository.Head.Tip?[path] is null;
    }

    /// <summary>
    /// A new instance per read: <see cref="StatusOptions"/> is mutable, and one <see cref="GitAssert"/> may be shared
    /// by tests that run in parallel, so no two reads may use the same instance.
    /// </summary>
    private static StatusOptions CreateStatusOptions()
    {
        return new StatusOptions
        {
            // An unstaged change shows when the working tree is compared with the index. Comparing HEAD with the index
            // is not needed.
            Show = StatusShowOption.WorkDirOnly,

            // Untracked files are left to NoUntrackedFiles. Off, libgit2 does not walk new folders at all.
            IncludeUntracked = false,
            IncludeIgnored = false,

            // git status lists a file moved without git mv as a deleted path plus an untracked one. With rename
            // detection on, libgit2 would pair the two, and the old path would no longer read as deleted.
            DetectRenamesInWorkDir = false,
        };
    }
}
