using System.Globalization;

namespace GitAssertions.FailureMessages;

/// <summary>
/// Prints <see cref="RunAllResult.Message"/>, the one text about all checks of a run: how many failed, which were
/// skipped, and the message of each failing check, as <see cref="FailureMessage"/> printed it.
/// </summary>
internal static class RunAllMessage
{
    /// <summary>
    /// The header, a line that names the skipped checks when there are any, and the message of each failing check with
    /// a blank line before it.
    /// </summary>
    /// <param name="ran">How many checks ran, healthy ones included.</param>
    /// <param name="failures">The results that failed, in the order of the run.</param>
    /// <param name="skipped">The checks that did not run because the caller skipped them.</param>
    public static string Format(int ran, IReadOnlyList<CheckResult> failures, IReadOnlyList<GitCheck> skipped)
    {
        // The message names what was skipped and never suggests skipping more: an agent told to make the tests pass
        // would do that first, instead of fixing the repository.
        return Header(failures.Count, ran)
            + (skipped.Count == 0 ? "" : $"{LineBreak.Lf}Skipped: {string.Join(", ", skipped)}.")
            + string.Concat(failures.Select(static failure => LineBreak.Lf + LineBreak.Lf + failure.Message));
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
