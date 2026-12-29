namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// Asks the checks and git the same questions about a <see cref="RealClone"/>, and lists where the answers differ. A
/// check that fails is no difference: many popular repositories track files that a rule ignores.
/// </summary>
/// <remarks>
/// NoNameClashes is only compared with itself, by itself and in RunAll, because git has no answer to its question.
/// </remarks>
internal static class RealCloneComparison
{
    /// <summary>What RunAll says about the clone, and where git says something else.</summary>
    public static async Task<(RunAllResult Result, IReadOnlyList<AnswerDifference> Differences)> RunAsync(RealClone clone)
    {
        var result = BothWays.RunAll(clone.Root);

        // Two letters, a space and the path. The second letter is the change that is not staged.
        var status = await clone.PathsAsync("status", "--porcelain", "-z", "--no-renames", "--untracked-files=no");
        var gitsAnswers = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            [nameof(GitAssert.NoUntrackedFiles)] = await clone.PathsAsync("ls-files", "-z", "-o", "--exclude-standard"),
            [nameof(GitAssert.NoTrackedIgnoredFiles)] =
                await clone.PathsAsync("ls-files", "-z", "-i", "-c", "--exclude-standard"),
            [nameof(GitAssert.NoUnstagedChanges)] =
                [.. status.Where(static line => line[1] != ' ').Select(static line => line[3..])],

            // Nothing was merged in a clone, so git has nothing to report here.
            [nameof(GitAssert.NoConflicts)] = [],
            [nameof(GitAssert.NoOperationInProgress)] = [],
        };

        List<AnswerDifference> differences = [];
        foreach (var check in result.Results)
        {
            if (!gitsAnswers.TryGetValue(check.Rule, out var gitsAnswer))
            {
                continue;
            }

            string[] files = check is { IsHealthy: false, Files.Count: 0 } ? [string.Empty] : [.. check.Files];
            differences.AddRange(files.Except(gitsAnswer, StringComparer.Ordinal)
                .Select(path => new AnswerDifference(check.Rule, path, ReportedByGit: false)));
            differences.AddRange(gitsAnswer.Except(files, StringComparer.Ordinal)
                .Select(path => new AnswerDifference(check.Rule, path, ReportedByGit: true)));
        }

        return (result, differences);
    }
}
