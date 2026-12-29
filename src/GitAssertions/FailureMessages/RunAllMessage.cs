using System.Globalization;

namespace GitAssertions.FailureMessages;

/// <summary>
/// Prints <see cref="RunAllResult.Message"/>, the one text about all checks of a run: how many failed, which were
/// skipped, and the message of each failing check, as <see cref="FailureMessage"/> printed it.
/// </summary>
internal static class RunAllMessage
{
    /// <summary>
    /// The header, a line that names the skipped checks when there are any, a line that names the folders when some checks
    /// looked only there, and the message of each failing check with a blank line before it.
    /// </summary>
    /// <param name="ran">How many checks ran, healthy ones included.</param>
    /// <param name="failures">The results that failed, in the order of the run.</param>
    /// <param name="skipped">The checks that did not run because the caller skipped them.</param>
    /// <param name="folders">The folders that the caller limited the run to.</param>
    /// <param name="limited">The checks that ran and looked only there. None when no folder was named.</param>
    public static string Format(
        int ran,
        IReadOnlyList<CheckResult> failures,
        IReadOnlyList<GitCheck> skipped,
        IReadOnlyList<GitPath> folders,
        IReadOnlyList<GitCheck> limited)
    {
        // The message names what was skipped and never suggests skipping more: an agent told to make the tests pass
        // would do that first, instead of fixing the repository.
        return Header(failures.Count, ran)
            + (skipped.Count == 0 ? "" : $"{LineBreak.Lf}Skipped: {string.Join(", ", skipped)}.")
            + (limited.Count == 0 ? "" : LineBreak.Lf + Limit(folders, limited))
            + string.Concat(failures.Select(static failure => LineBreak.Lf + LineBreak.Lf + failure.Message));
    }

    /// <summary>
    /// The files directly in a folder above are named too, because without that a failure in the root would look like a
    /// mistake.
    /// </summary>
    private static string Limit(IReadOnlyList<GitPath> folders, IReadOnlyList<GitCheck> limited)
    {
        return $"Only in {string.Join(", ", folders.Select(PrintedPath.Format))} and directly in the folders above: "
            + $"{string.Join(", ", limited)}.";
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
