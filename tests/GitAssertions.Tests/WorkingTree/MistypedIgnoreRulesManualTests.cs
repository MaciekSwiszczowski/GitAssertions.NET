using CsCheck;

using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests.WorkingTree;

/// <summary>
/// Looks for a typing error in a <c>.gitignore</c> file that git reads in one way and the checks in another, such as
/// <c>bin\</c> instead of <c>bin/</c>. git is the judge, as in <see cref="RandomIgnoreRulesTests"/>, whose rules have no
/// such errors. Run it by hand after a change to how the checks read ignore rules; README (Build) says how.
/// </summary>
/// <remarks>
/// It is explicit, so CI and a plain <c>dotnet test</c> never run it: it takes a minute, and tries other rules each time.
/// An explicit test belongs in a class whose name ends in <c>ManualTests</c>: the mutation testing tool Stryker.NET
/// handles explicit tests wrongly, and leaves these classes out by that name.
/// </remarks>
[Trait("Category", TestCategories.Integration)]
public sealed class MistypedIgnoreRulesManualTests
{
    /// <summary>
    /// How long the test looks for a set of rules that fails, and then for a smaller one. It is a time and not a number
    /// of sets, because each one starts two git processes, and how many it takes to find the smallest is not known.
    /// </summary>
    private const int SearchSeconds = 60;

    /// <summary>
    /// Longer than the search. At the end of the timeout git is stopped, and CsCheck would report that as a set of rules
    /// that fails.
    /// </summary>
    private const int TimeoutMilliseconds = 4 * TestTimeouts.DefaultMilliseconds;

    // Trigger: Someone mistypes a rule in one of a repository's .gitignore files: one character too many, such as a
    //          backslash at its end.
    // Behavior: NoUntrackedFiles and NoTrackedIgnoredFiles still find the files that git ls-files finds, by themselves
    //           and in RunAll.
    // Assertion: No set of rules tried in a minute gives another answer than git's. A failure prints the smallest set
    //            found that does, and the files only one side reports.
    [Fact(Explicit = true, Timeout = TimeoutMilliseconds)]
    [Trait("Pending", "T9.52")]
    public async Task Checks_MistypedIgnoreRules_ReportTheFilesGitReports()
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();
        await IgnoreRulesTree.WriteToAsync(repo);

        // Assert
        await IgnoreRuleSetGenerator.Mistyped.SampleAsync(
            async rules => (await RandomIgnoreRulesComparison.FindDifferenceAsync(repo, rules)).ShouldBeEmpty(),
            time: SearchSeconds,
            threads: 1); // the sets are written into one repository, one after the other
    }
}
