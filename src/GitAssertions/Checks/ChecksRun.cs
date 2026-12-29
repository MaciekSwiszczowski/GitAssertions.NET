namespace GitAssertions.Checks;

/// <summary>
/// What <see cref="AllChecks"/> did in one <see cref="GitAssert.RunAll(RunAllOptions)"/>, for the result and its
/// message. The message says what was left out, so that nobody takes a run that did less for a full one.
/// </summary>
/// <param name="Results">The result of each check that ran, in the order of the run.</param>
/// <param name="Skipped">The checks that <see cref="RunAllOptions.Skip"/> left out, in the same order.</param>
/// <param name="Folders">The folders that <see cref="RunAllOptions.Folders"/> names. None means everything.</param>
/// <param name="Limited">The checks that ran and looked only in the <paramref name="Folders"/>.</param>
internal sealed record ChecksRun(
    IReadOnlyList<CheckResult> Results,
    IReadOnlyList<GitCheck> Skipped,
    IReadOnlyList<GitPath> Folders,
    IReadOnlyList<GitCheck> Limited);
