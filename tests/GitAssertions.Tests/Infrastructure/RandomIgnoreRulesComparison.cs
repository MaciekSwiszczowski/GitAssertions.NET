using GitAssertions.Tests.WorkingTree;

namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// Runs <see cref="GitAssert.NoUntrackedFiles"/> and <see cref="GitAssert.NoTrackedIgnoredFiles"/> on random ignore
/// rules, asks git the same question, and reports where the two answers differ. <see cref="RandomIgnoreRulesTests"/>
/// does so for a few rule sets in every run, and <see cref="RandomIgnoreRulesManualTests"/> for many, by hand.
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
        var rules = new RandomIgnoreRules(repo, seed);
        await rules.CreateTreeAsync();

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

        return differences;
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
