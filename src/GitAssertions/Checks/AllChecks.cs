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
    /// <para>
    /// <see cref="RunAllOptions.Folders"/> limits those that walk through the working tree. The others read little, and
    /// what they look for concerns everybody: an unresolved conflict blocks every commit, wherever it is.
    /// </para>
    /// </summary>
    private static readonly (GitCheck Check, bool CanBeLimited, Func<RepositoryContents, CheckResult> Run)[] InOrder =
    [
        (GitCheck.NoUntrackedFiles, true, NoUntrackedFilesCheck.Run),
        (GitCheck.NoUnstagedChanges, true, NoUnstagedChangesCheck.Run),
        (GitCheck.NoConflicts, false, static contents => NoConflictsCheck.Run(contents.Repository)),
        (GitCheck.NoOperationInProgress, false, static contents => NoOperationInProgressCheck.Run(contents.Repository)),
        (GitCheck.NoTrackedIgnoredFiles, true, NoTrackedIgnoredFilesCheck.Run),
        (GitCheck.NoNameClashes, false, NoNameClashesCheck.Run),
    ];

    /// <summary>Runs every check that <paramref name="options"/> do not skip.</summary>
    /// <exception cref="ArgumentException">The repository has no folder that the options name.</exception>
    public static ChecksRun Run(RepositoryContents contents, RunAllOptions options)
    {
        var results = new List<CheckResult>();
        var skipped = new List<GitCheck>();
        var limited = new List<GitCheck>();
        var inFolders = contents.LimitedTo(options.Folders);

        // First, so that its message stands above the one of NoUntrackedFiles, which offers to add the files.
        if (options.MustBeIgnored.Count > 0)
        {
            var mustBeIgnored = options.MustBeIgnored.Select(static path => new GitPath(path));
            results.Add(MustBeIgnoredCheck.Run(contents, mustBeIgnored));
            contents.Repository.Ignore.ResetAllTemporaryRules();
        }

        foreach (var (check, canBeLimited, runCheck) in InOrder)
        {
            if (options.Skip.Contains(check))
            {
                skipped.Add(check);
                continue;
            }

            if (canBeLimited && options.Folders.Count > 0)
            {
                limited.Add(check);
            }

            results.Add(runCheck(canBeLimited ? inFolders : contents));

            // A check may have added ignore rules in memory (DroppedIgnoreRules). The next check must not see them:
            // rules in memory beat every .gitignore, even a new one that is not in the index and decides otherwise.
            contents.Repository.Ignore.ResetAllTemporaryRules();
        }

        return new ChecksRun(results, skipped, inFolders.Folders.Named, limited);
    }
}
