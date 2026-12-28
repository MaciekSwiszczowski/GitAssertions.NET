using GitAssertions.Tests.Infrastructure;
using GitAssertions.WorkingTree;

namespace GitAssertions.Tests.WorkingTree;

/// <summary>
/// Lets git judge how <see cref="GitAssert.NoUntrackedFiles"/> and <see cref="GitAssert.NoTrackedIgnoredFiles"/> read
/// ignore rules. libgit2 reads some rules differently from git, and the checks make up for it
/// (<see cref="DroppedIgnoreRules"/>). A hand-written scenario shows only a case someone thought of, so this test
/// compares the two answers on random rules.
/// </summary>
/// <remarks>
/// It is a value test, not a snapshot: what matters is that both sides report the same files, and the check tests pin
/// the messages.
/// </remarks>
[Trait("Category", TestCategories.Integration)]
public sealed class RandomIgnoreRulesTests
{
    /// <summary>
    /// How many rule sets one row of the long run tries. The rows run in parallel, each on a repository of its own.
    /// </summary>
    private const int LongRun = 500;

    /// <summary>Room for <see cref="LongRun"/> rule sets, each of which starts two git processes.</summary>
    private const int LongRunTimeoutMilliseconds = 20 * TestTimeouts.DefaultMilliseconds;

    // Trigger: A repository's .gitignore files, the root one and nested ones, hold rules that ignore a path, bring it
    //          back, and ignore it again, in any order.
    // Behavior: NoUntrackedFiles and NoTrackedIgnoredFiles find the files that git ls-files finds, by themselves and in
    //           RunAll. The explicit rows are a longer run by hand, for a change to how the checks read ignore rules;
    //           new seeds give new rules.
    // Assertion: No rule set gives another answer than git's. A failure lists each set that does, with the files only
    //            one side reports.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData(922, 40)]
    [InlineData(1, LongRun, Explicit = true, Timeout = LongRunTimeoutMilliseconds)]
    [InlineData(2, LongRun, Explicit = true, Timeout = LongRunTimeoutMilliseconds)]
    [InlineData(3, LongRun, Explicit = true, Timeout = LongRunTimeoutMilliseconds)]
    [InlineData(4, LongRun, Explicit = true, Timeout = LongRunTimeoutMilliseconds)]
    public async Task Checks_RandomIgnoreRules_ReportTheFilesGitReports(int seed, int ruleSets)
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();
        var rules = new RandomIgnoreRules(repo, seed);
        await rules.CreateTreeAsync();

        // Act
        List<string> differences = [];
        for (var number = 1; number <= ruleSets; number++)
        {
            var ruleSet = rules.WriteNextSet();
            var git = GitAssert.Open(repo.Root);

            // -o lists untracked files, -i -c tracked ones that a rule matches: https://git-scm.com/docs/git-ls-files
            var untracked = repo.GitAsync("ls-files", "-z", "-o", "--exclude-standard");
            var trackedIgnored = repo.GitAsync("ls-files", "-z", "-i", "-c", "--exclude-standard");

            var inRunAll = git.RunAll().Results.ToDictionary(static result => result.Rule, StringComparer.Ordinal);
            var difference = Difference("by itself", git.NoUntrackedFiles(), await untracked)
                + Difference("by itself", git.NoTrackedIgnoredFiles(), await trackedIgnored)
                + Difference("in RunAll", inRunAll[nameof(git.NoUntrackedFiles)], await untracked)
                + Difference("in RunAll", inRunAll[nameof(git.NoTrackedIgnoredFiles)], await trackedIgnored);
            if (difference.Length > 0)
            {
                differences.Add($"{Environment.NewLine}set {number}: {ruleSet}{difference}");
            }
        }

        // Assert
        differences.ShouldBeEmpty();
    }

    /// <summary>The files only one side reports, or nothing when both report the same.</summary>
    private static string Difference(string way, CheckResult result, string gitOutput)
    {
        var expected = gitOutput.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        string[] missing = [.. expected.Except(result.Files, StringComparer.Ordinal)];
        string[] extra = [.. result.Files.Except(expected, StringComparer.Ordinal)];
        return missing.Length + extra.Length == 0
            ? string.Empty
            : $"{Environment.NewLine}  {result.Rule} {way}: only git reports [{string.Join(", ", missing)}], "
              + $"only the check reports [{string.Join(", ", extra)}]";
    }
}
