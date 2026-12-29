using GitAssertions.Tests.IgnoreRules;

namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// Runs <see cref="GitAssert.NoUntrackedFiles"/> and <see cref="GitAssert.NoTrackedIgnoredFiles"/> on random ignore
/// rules, asks git the same question, and reports where the two answers differ. <see cref="RandomIgnoreRulesTests"/>
/// does so for a few rule sets in every run, <see cref="RandomIgnoreRulesManualTests"/> for many, by hand, and
/// <see cref="MistypedIgnoreRulesManualTests"/> for rules with typing errors.
/// </summary>
internal static class RandomIgnoreRulesComparison
{
    /// <summary>
    /// Tries that many rule sets in one new repository. The result has one text for each set on which the checks and
    /// git differ, with the files only one side reports.
    /// </summary>
    public static async Task<IReadOnlyList<string>> FindDifferencesAsync(int seed, int ruleSets)
    {
        using var repo = TempRepo.CreateUnborn();
        await IgnoreRulesTree.WriteToAsync(repo);
        var rules = new RandomIgnoreRules(seed);

        List<string> differences = [];
        for (var number = 1; number <= ruleSets; number++)
        {
            var ruleSet = rules.Next();
            var difference = await FindDifferenceAsync(repo, ruleSet);
            if (difference.Length > 0)
            {
                differences.Add($"{Environment.NewLine}set {number}: {ruleSet}{difference}");
            }
        }

        return differences;
    }

    /// <summary>
    /// Writes one set of rules into <paramref name="repo"/>, which holds the <see cref="IgnoreRulesTree"/>, and compares
    /// the checks with git. The result is the files that only one side reports, or nothing when both report the same.
    /// </summary>
    public static async Task<string> FindDifferenceAsync(TempRepo repo, IgnoreRuleSet ruleSet)
    {
        ruleSet.WriteTo(repo);
        var git = GitAssert.Open(repo.Root);

        // -o lists untracked files, -i -c tracked ones that a rule matches: https://git-scm.com/docs/git-ls-files
        var untracked = repo.GitAsync("ls-files", "-z", "-o", "--exclude-standard");
        var trackedIgnored = repo.GitAsync("ls-files", "-z", "-i", "-c", "--exclude-standard");

        var inRunAll = git.RunAll().Results.ToDictionary(static result => result.Rule, StringComparer.Ordinal);
        return Difference("by itself", git.NoUntrackedFiles(), await untracked)
            + Difference("by itself", git.NoTrackedIgnoredFiles(), await trackedIgnored)
            + Difference("in RunAll", inRunAll[nameof(git.NoUntrackedFiles)], await untracked)
            + Difference("in RunAll", inRunAll[nameof(git.NoTrackedIgnoredFiles)], await trackedIgnored);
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
