using System.Globalization;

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
    /// NoConflicts, NoOperationInProgress, NoTrackedIgnoredFiles. A check that <see cref="RunAllOptions.Skip"/> lists
    /// has no result. The check of <see cref="RunAllOptions.MustBeIgnored"/>, when it runs, comes before them all.
    /// </summary>
    public IReadOnlyList<CheckResult> Results { get; }

    /// <summary>
    /// The entries of <see cref="Results"/> that failed, in the same order. Empty when everything passed.
    /// </summary>
    public IReadOnlyList<CheckResult> Failures { get; }

    /// <summary>True only when every check that ran is healthy, so also when every check was skipped.</summary>
    public bool IsHealthy => Failures.Count == 0;

    /// <summary>
    /// <c>All Git checks passed.</c> when healthy. Otherwise a header, such as <c>2 of 5 Git checks failed.</c>, then
    /// the <see cref="CheckResult.Message"/> of each failing check, unchanged and in the order of
    /// <see cref="Results"/>, with a blank line before each. Fix commands are suggestions: read one before running it.
    /// <para>
    /// When checks were skipped, the second line names them, healthy or not: <c>Skipped: NoConflicts.</c>. When all of
    /// them were, the first line is <c>No Git checks ran.</c>.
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
    /// Builds the result from the result of each check that ran, in the order they ran, the checks that were skipped,
    /// in the order they would have run, and the two numbers about the run.
    /// </summary>
    internal static RunAllResult Create(
        IReadOnlyList<CheckResult> results,
        IReadOnlyList<GitCheck> skipped,
        int trackedFileCount,
        TimeSpan duration)
    {
        // Both lists are copies, so a later change of the caller's list does not reach the result. They are typed as
        // the read-only interface, so the collection expression builds a list that cannot be cast back and edited, as
        // an array or a List<T> assigned here could be.
        IReadOnlyList<CheckResult> failures = [.. results.Where(static result => !result.IsHealthy)];

        // The message names what was skipped and never suggests skipping more: an agent told to make the tests pass
        // would do that first, instead of fixing the repository.
        var message = Header(failures.Count, results.Count)
            + (skipped.Count == 0 ? "" : $"{LineBreak.Lf}Skipped: {string.Join(", ", skipped)}.")
            + string.Concat(failures.Select(static failure => LineBreak.Lf + LineBreak.Lf + failure.Message));

        return new RunAllResult([.. results], failures, message, trackedFileCount, duration);
    }

    private static string Header(int failed, int ran)
    {
        if (ran == 0)
        {
            return "No Git checks ran.";
        }

        return failed == 0
            ? "All Git checks passed."
            : string.Create(CultureInfo.InvariantCulture, $"{failed} of {ran} Git checks failed.");
    }
}
