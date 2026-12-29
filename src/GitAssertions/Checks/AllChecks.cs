using GitAssertions.WorkingTree;

namespace GitAssertions.Checks;

/// <summary>
/// Runs the checks one after another on one open repository, for <see cref="GitAssert.RunAll(RunAllOptions)"/>: which
/// checks there are, in what order, and what keeps one from changing the answer of the next.
/// </summary>
internal static class AllChecks
{
    /// <summary>
    /// Every check of <see cref="GitAssert.RunAll()"/>, in the order they run, with the member that skips it. The order
    /// is that of <see cref="RunAllResult.Results"/>, so changing it changes what a caller sees.
    /// </summary>
    private static readonly (GitCheck Check, Func<RepositoryContents, CheckResult> Run)[] InOrder =
    [
        (GitCheck.NoUntrackedFiles, NoUntrackedFilesCheck.Run),
        (GitCheck.NoUnstagedChanges, static contents => NoUnstagedChangesCheck.Run(contents.Repository)),
        (GitCheck.NoConflicts, static contents => NoConflictsCheck.Run(contents.Repository)),
        (GitCheck.NoOperationInProgress, static contents => NoOperationInProgressCheck.Run(contents.Repository)),
        (GitCheck.NoTrackedIgnoredFiles, NoTrackedIgnoredFilesCheck.Run),
        (GitCheck.NoNameClashes, NoNameClashesCheck.Run),
    ];

    /// <summary>
    /// The result of each check that ran, and the checks that <see cref="RunAllOptions.Skip"/> left out, both in the
    /// order of the run.
    /// </summary>
    public static (IReadOnlyList<CheckResult> Results, IReadOnlyList<GitCheck> Skipped) Run(
        RepositoryContents contents,
        RunAllOptions options)
    {
        var results = new List<CheckResult>();
        var skipped = new List<GitCheck>();

        // First, so that its message stands above the one of NoUntrackedFiles, which offers to add the files.
        if (options.MustBeIgnored.Count > 0)
        {
            GitPath[] mustBeIgnored = [.. options.MustBeIgnored.Select(static path => new GitPath(path))];
            results.Add(MustBeIgnoredCheck.Run(contents, mustBeIgnored));
            contents.Repository.Ignore.ResetAllTemporaryRules();
        }

        foreach (var (check, runCheck) in InOrder)
        {
            if (options.Skip.Contains(check))
            {
                skipped.Add(check);
                continue;
            }

            results.Add(runCheck(contents));

            // A check may have added ignore rules in memory (DroppedIgnoreRules). The next check must not see them:
            // rules in memory beat every .gitignore, even a new one that is not in the index and decides otherwise.
            contents.Repository.Ignore.ResetAllTemporaryRules();
        }

        return (results, skipped);
    }
}
