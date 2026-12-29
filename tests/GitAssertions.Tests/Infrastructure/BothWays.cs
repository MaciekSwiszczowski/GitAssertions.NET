namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// Runs a check in the two ways a user can: by itself, and in <see cref="GitAssert.RunAll()"/>, where all checks read
/// one open repository and share one walk over the disk. Both must give the same answer, so every repository that a
/// check test or a script builds is read through here.
/// </summary>
/// <remarks>
/// The two answers are compared here and not in the tests. A test ends in a snapshot, which pins the answer, and
/// asserts nothing else.
/// </remarks>
internal static class BothWays
{
    /// <summary>What <paramref name="check"/> answers by itself, which is also what it answers in RunAll.</summary>
    /// <param name="root">The root folder of the repository.</param>
    /// <param name="check">One check, such as <c>static git => git.NoConflicts()</c>.</param>
    public static CheckResult Run(string root, Func<GitAssert, CheckResult> check)
    {
        var git = GitAssert.Open(root);
        var byItself = check(git);
        var inRunAll = git.RunAll().Results
            .Single(result => string.Equals(result.Rule, byItself.Rule, StringComparison.Ordinal));

        ShouldBeSame(inRunAll, byItself);
        return byItself;
    }

    /// <summary>What RunAll answers, where each result is also what its check answers by itself.</summary>
    /// <param name="root">The root folder of the repository.</param>
    public static RunAllResult RunAll(string root)
    {
        var git = GitAssert.Open(root);
        var result = git.RunAll();
        CheckResult[] byThemselves =
        [
            git.NoUntrackedFiles(),
            git.NoUnstagedChanges(),
            git.NoConflicts(),
            git.NoOperationInProgress(),
            git.NoTrackedIgnoredFiles(),
            git.NoNameClashes(),
        ];

        // A check that is missing in the list above fails here.
        result.Results.Count.ShouldBe(byThemselves.Length);
        foreach (var (inRunAll, byItself) in result.Results.Zip(byThemselves))
        {
            ShouldBeSame(inRunAll, byItself);
        }

        return result;
    }

    private static void ShouldBeSame(CheckResult inRunAll, CheckResult byItself)
    {
        inRunAll.ShouldBeEquivalentTo(byItself, $"{byItself.Rule} in RunAll differs from the check called by itself.");
    }
}
