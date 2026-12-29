using System.Globalization;

using GitAssertions.Fixes;
using GitAssertions.Messages;

using LibGit2Sharp;

namespace GitAssertions.Checks;

/// <summary>
/// The NoConflicts check: fails for every file that still has conflicting versions in the index, which
/// <c>git ls-files -u</c> lists and <c>git status</c> shows as unmerged. It reads the index alone, not the working
/// tree: a file counts as resolved once <c>git add</c> has replaced its versions with one entry, whatever the file on
/// disk holds, conflict markers included.
/// </summary>
internal static class NoConflictsCheck
{
    private const string Rule = nameof(GitCheck.NoConflicts);

    // git add resolves every kind of conflict: it stages the file as it is on disk, or its removal when the resolution
    // was to delete it.
    private static readonly IReadOnlyList<FixStep> Fixes =
    [
        FixStep.WithPaths("Fix: resolve the conflicts in each file, then run:", "git add"),
    ];

    public static CheckResult Run(Repository repository)
    {
        // Nearly every index has no conflict, and libgit2 can say so by itself. Listing the conflicts makes LibGit2Sharp
        // create an object for every entry of the index first, which is slow in a large repository.
        if (repository.Index.IsFullyMerged)
        {
            return CheckResult.Healthy(Rule);
        }

        GitPath[] paths = [.. repository.Index.Conflicts.Select(PathOf)];
        var summary = paths.Length == 1
            ? "1 file has unresolved conflicts."
            : string.Create(CultureInfo.InvariantCulture, $"{paths.Length} files have unresolved conflicts.");

        FailureEntry[] entries = [.. paths.Select(static path => FailureEntry.Change(EntryKind.Conflicted, path))];
        return CheckResult.Failing(Rule, summary, entries, Fixes, paths);
    }

    /// <summary>
    /// The path of a conflicted file. Its versions in the index all share one path, but any one of them may be
    /// missing: a file both sides added has no common ancestor, and a file one side deleted has no version from that
    /// side.
    /// </summary>
    private static GitPath PathOf(Conflict conflict)
    {
        return new GitPath((conflict.Ancestor ?? conflict.Ours ?? conflict.Theirs).Path);
    }
}
