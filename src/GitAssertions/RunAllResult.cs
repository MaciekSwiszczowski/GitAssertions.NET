using GitAssertions.Checks;
using GitAssertions.FailureMessages;

namespace GitAssertions;

/// <summary>
/// What <see cref="GitAssert.RunAll()"/> found: the result of every check that ran, the ones that failed, and one
/// message for a person. In a test, assert on <see cref="IsHealthy"/> and pass <see cref="Message"/> as the failure
/// text, for example <c>Assert.True(result.IsHealthy, result.Message)</c>.
/// </summary>
public sealed class RunAllResult
{
    private RunAllResult(
        IReadOnlyList<CheckResult> results,
        IReadOnlyList<CheckResult> failures,
        string message,
        int trackedFileCount,
        TimeSpan duration)
    {
        Results = results;
        Failures = failures;
        Message = message;
        TrackedFileCount = trackedFileCount;
        Duration = duration;
    }

    /// <summary>
    /// One result per check that ran, healthy ones included, in a fixed order: NoUntrackedFiles, NoUnstagedChanges,
    /// NoConflicts, NoOperationInProgress, NoTrackedIgnoredFiles, NoNameClashes. A check that
    /// <see cref="RunAllOptions.Skip"/> lists has no result. The check of <see cref="RunAllOptions.MustBeIgnored"/>,
    /// when it runs, comes before them all.
    /// </summary>
    public IReadOnlyList<CheckResult> Results { get; }

    /// <summary>
    /// The entries of <see cref="Results"/> that failed, in the same order. Empty when everything passed.
    /// </summary>
    public IReadOnlyList<CheckResult> Failures { get; }

    /// <summary>True only when every check that ran is healthy, so also when every check was skipped.</summary>
    public bool IsHealthy => Failures.Count == 0;

    /// <summary>
    /// <c>All Git checks passed.</c> when healthy. Otherwise a header, such as <c>2 of 6 Git checks failed.</c>, then
    /// the <see cref="CheckResult.Message"/> of each failing check, unchanged and in the order of
    /// <see cref="Results"/>, with a blank line before each. Fix commands are suggestions: read one before running it.
    /// <para>
    /// When checks were skipped, the second line names them, healthy or not: <c>Skipped: NoConflicts.</c>. When all of
    /// them were, the first line is <c>No Git checks ran.</c>.
    /// </para>
    /// <para>
    /// When <see cref="RunAllOptions.Folders"/> limited the run, the next line names the folders and the checks that
    /// looked only there, healthy or not.
    /// </para>
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// How many files Git tracks: the number of paths in the index. A file with an unresolved conflict counts once.
    /// Untracked files are not in the number, and a skipped check does not change it. Log it with
    /// <see cref="Duration"/> to show that a healthy run looked at the repository.
    /// </summary>
    public int TrackedFileCount { get; }

    /// <summary>
    /// How long the whole call took, with opening and closing the repository. It differs from run to run, so
    /// <see cref="Message"/> leaves it out.
    /// </summary>
    public TimeSpan Duration { get; }

    /// <summary>
    /// Builds the result from what the checks did, and the two numbers about the run.
    /// </summary>
    internal static RunAllResult Create(ChecksRun run, int trackedFileCount, TimeSpan duration)
    {
        // Both lists are copies, so a later change of the caller's list does not reach the result. They are typed as
        // the read-only interface, so the collection expression builds a list that cannot be cast back and edited, as
        // an array or a List<T> assigned here could be.
        IReadOnlyList<CheckResult> failures = [.. run.Results.Where(static result => !result.IsHealthy)];

        var message = RunAllMessage.Format(run.Results.Count, failures, run.Skipped, run.Folders, run.Limited);
        return new RunAllResult([.. run.Results], failures, message, trackedFileCount, duration);
    }
}
