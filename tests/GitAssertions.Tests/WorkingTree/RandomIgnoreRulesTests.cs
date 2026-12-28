using GitAssertions.Tests.Infrastructure;
using GitAssertions.WorkingTree;

namespace GitAssertions.Tests.WorkingTree;

/// <summary>
/// Lets git judge how <see cref="GitAssert.NoUntrackedFiles"/> and <see cref="GitAssert.NoTrackedIgnoredFiles"/> read
/// ignore rules. libgit2 reads some rules differently from git, and the checks make up for it
/// (<see cref="DroppedIgnoreRules"/>). A hand-written scenario shows only a case someone thought of, so this test
/// compares the two answers on random rules. <see cref="RandomIgnoreRulesManualTests"/> tries many more of them.
/// </summary>
/// <remarks>
/// It is a value test, not a snapshot: what matters is that both sides report the same files, and the check tests pin
/// the messages.
/// </remarks>
[Trait("Category", TestCategories.Integration)]
public sealed class RandomIgnoreRulesTests
{
    // Trigger: A repository's .gitignore files, the root one and nested ones, hold rules that ignore a path, bring it
    //          back, and ignore it again, in any order.
    // Behavior: NoUntrackedFiles and NoTrackedIgnoredFiles find the files that git ls-files finds, by themselves and in
    //           RunAll.
    // Assertion: None of 40 rule sets gives another answer than git's. A failure lists each set that does, with the
    //            files only one side reports.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task Checks_RandomIgnoreRules_ReportTheFilesGitReports()
    {
        // Act
        var differences = await RandomIgnoreRulesComparison.FindDifferencesAsync(seed: 922, ruleSets: 40);

        // Assert
        differences.ShouldBeEmpty();
    }
}
