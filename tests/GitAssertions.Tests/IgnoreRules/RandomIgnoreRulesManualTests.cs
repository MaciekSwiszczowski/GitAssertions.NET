using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests.IgnoreRules;

/// <summary>
/// The long run of <see cref="RandomIgnoreRulesTests"/>: 2,000 random sets of ignore rules instead of 40, with git as
/// the judge. Run it by hand after a change to how the checks read ignore rules; README (Build) says how.
/// </summary>
/// <remarks>
/// The rows are explicit, so CI and a plain <c>dotnet test</c> never run them. An explicit test belongs in a class whose
/// name ends in <c>ManualTests</c>: the mutation testing tool Stryker.NET handles explicit tests wrongly, and leaves
/// these classes out by that name.
/// </remarks>
[Trait("Category", TestCategories.Integration)]
public sealed class RandomIgnoreRulesManualTests
{
    /// <summary>How many rule sets one row tries. The rows run in parallel, each on a repository of its own.</summary>
    private const int RuleSets = 500;

    /// <summary>Room for <see cref="RuleSets"/> rule sets, each of which starts two git processes.</summary>
    private const int TimeoutMilliseconds = 20 * TestTimeouts.DefaultMilliseconds;

    // Trigger: A developer changed how the checks read ignore rules, and runs this test on many random .gitignore files.
    // Behavior: NoUntrackedFiles and NoTrackedIgnoredFiles find the files that git ls-files finds, by themselves and in
    //           RunAll. New seeds give new rules.
    // Assertion: No rule set gives another answer than git's. A failure lists each set that does, with the files only
    //            one side reports.
    [Theory(Explicit = true, Timeout = TimeoutMilliseconds)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public async Task Checks_ManyRandomIgnoreRules_ReportTheFilesGitReports(int seed)
    {
        // Act
        var differences = await RandomIgnoreRulesComparison.FindDifferencesAsync(seed, RuleSets);

        // Assert
        differences.ShouldBeEmpty();
    }
}
