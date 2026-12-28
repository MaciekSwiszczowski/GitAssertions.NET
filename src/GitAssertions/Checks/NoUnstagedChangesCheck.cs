using System.Globalization;

using GitAssertions.Fixes;
using GitAssertions.Messages;
using GitAssertions.WorkingTree;

using LibGit2Sharp;

namespace GitAssertions.Checks;

/// <summary>
/// The NoUnstagedChanges check: fails for every tracked file whose working-tree copy differs from the index, edited or
/// deleted. The failure message puts the kind of change in front of each file it lists, such as
/// <c>modified: readme.txt</c>. A sentence in it says that the changes can be discarded.
/// <para>
/// A file recorded with <c>git add -N</c> (intent to add) has a kind of its own, and when it is the only kind, that
/// sentence is left out: Git holds the file with no content, so discarding its change would empty it.
/// </para>
/// </summary>
internal static class NoUnstagedChangesCheck
{
    private const string Rule = "NoUnstagedChanges";

    /// <summary>
    /// The kind of a file recorded with <c>git add -N</c>, which Git holds with no content: <c>git status</c> prints it
    /// as <c> A</c> and lists it as <c>new file</c>.
    /// </summary>
    private const string IntentToAddKind = "new (intent to add)";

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
            var kind = IntentToAdd.IsRecordedFor(repository, entry.FilePath) ? IntentToAddKind : "modified";
            return FailureEntry.Change(kind, entry.FilePath);
        }

        return state.HasFlag(FileStatus.DeletedFromWorkdir) ? FailureEntry.Change("deleted", entry.FilePath) : null;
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
