using System.Diagnostics;
using System.Globalization;

using GitAssertions.Logging;
using GitAssertions.Tests.Infrastructure;
using GitAssertions.Tests.Infrastructure.RealRepositories;

namespace GitAssertions.Tests;

/// <summary>
/// Runs the checks on popular public repositories, with git as the judge. The other tests build small repositories,
/// each around a case that someone knew; this one finds the cases that nobody thought of.
/// </summary>
/// <remarks>
/// Run it by hand; README (Build) says how. CI and a plain <c>dotnet test</c> never run it: the rows are explicit,
/// because they download several GB and keep a machine busy. So the repositories go one after another, and the test
/// process and every git it starts give way to other programs.
/// <para>
/// What was found can be read later in two places. The log of <see cref="LoggedGitAssert"/> has the whole result for
/// every unchanged clone, and for a changed one on which git disagrees. <see cref="RealRepositoriesReport"/> has the
/// rest.
/// </para>
/// <para>
/// It is a value test and not a snapshot: it is about the differences from git, and what the checks find in somebody
/// else's repository is no expectation of ours.
/// </para>
/// </remarks>
[Collection(NonParallelCollectionForPerformanceTests.Name)]
[Trait("Category", TestCategories.RealRepositories)]
public sealed class RealRepositoriesManualTests(RealRepositoriesFixture fixture, ITestOutputHelper output)
    : IClassFixture<RealRepositoriesFixture>
{
    /// <summary>Two hours for one repository. It only ends a hang: one seed takes seconds, or a minute on a large one.</summary>
    private const int TimeoutMilliseconds = 2 * 60 * 60 * 1_000;

    /// <summary>One row for each repository, by its name.</summary>
    public static TheoryData<string> Repositories => [.. RealRepository.All.Select(static repository => repository.Name)];

    // Trigger: A developer changed how the checks read a repository, and runs them on repositories of other people: on
    //          the fresh clone, and after 50 random changes for each seed.
    // Behavior: The checks report the files that git reports, each by itself and in RunAll.
    // Assertion: No difference from git's answer, apart from those of a known defect. A failure lists the path, who
    //            reports it, the ignore rule that matches, and a short list of changes that shows it.
    [Theory(Explicit = true, Timeout = TimeoutMilliseconds)]
    [MemberData(nameof(Repositories))]
    public async Task Checks_RealRepository_ReportTheFilesGitReports(string name)
    {
        // Arrange
        using var process = Process.GetCurrentProcess();
        process.PriorityClass = ProcessPriorityClass.BelowNormal;
        var repository = RealRepository.All.Single(any => string.Equals(any.Name, name, StringComparison.Ordinal));
        Write($"{repository.Name} {repository.Commit}: {repository.Why}");
        var clone = await RealClone.OpenAsync(
            fixture.Settings.Folder, repository, TestContext.Current.CancellationToken);

        // Act
        LoggedGitAssert.RunAll(clone.Root);
        List<string> differences = [.. await CompareAsync(clone, "fresh", [])];
        foreach (var seed in fixture.Settings.Seeds)
        {
            TestContext.Current.CancellationToken.ThrowIfCancellationRequested();
            var state = string.Create(CultureInfo.InvariantCulture, $"seed {seed}");
            await clone.ResetAsync();
            var changes = await RandomRepositoryChanges.ChooseAsync(clone, seed);
            foreach (var change in changes)
            {
                await change.MakeAsync(clone);
            }

            differences.AddRange(await CompareAsync(clone, state, changes));
        }

        await clone.ResetAsync();

        // Assert
        differences.ShouldBeEmpty();
    }

    /// <summary>
    /// Compares the clone as it is now with git, writes the outcome to the report, and returns a text for each
    /// difference.
    /// </summary>
    private async Task<IReadOnlyList<string>> CompareAsync(
        RealClone clone,
        string state,
        IReadOnlyList<RepositoryChange> changes)
    {
        // Before the run: it is all that is left of a run that takes the process down.
        Write($"  {state}: started");
        var (result, all) = await RealCloneComparison.RunAsync(clone);
        AnswerDifference[] differences =
            [.. all.Where(difference => !KnownDifference.Explains(difference, changes))];
        var failures = result.Failures.Select(
            static check => string.Create(CultureInfo.InvariantCulture, $"{check.Rule} {check.Files.Count}"));
        Write(string.Create(
            CultureInfo.InvariantCulture,
            $"  {state}: {result.TrackedFileCount} files, RunAll {result.Duration.TotalMilliseconds:F0} ms, {differences.Length} differences from git, {all.Count - differences.Length} known. Found: {string.Join(", ", failures)}"));
        if (differences.Length == 0)
        {
            return [];
        }

        // Only now, so that hundreds of changed clones do not bury the other repositories in the log.
        LoggedGitAssert.RunAll(clone.Root);

        List<string> texts = [];
        foreach (var difference in differences)
        {
            // Git prints the file, the line and the rule, and for a path that no rule matches only the path.
            var rule = await clone.TryGitAsync("check-ignore", "-v", "-n", "--no-index", "--", difference.Path);
            texts.Add($"{state}: {difference}. Ignore rule: {(rule.StandardOutput + rule.StandardError).Trim()}");
        }

        // The first one only: a difference often comes with others of the same cause, and each try takes seconds.
        var needed = await ChangeReducer.ReduceAsync(clone, changes, differences[0]);
        texts.AddRange(needed.Select(change => $"{state}: needed for the first difference: {change}"));
        texts.ForEach(text => Write($"    {text}"));
        return texts;
    }

    private void Write(string line)
    {
        fixture.Report.Write(line);
        output.WriteLine(line);
    }
}
