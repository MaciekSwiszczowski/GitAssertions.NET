using System.Diagnostics;
using System.Globalization;

using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests;

/// <summary>
/// Measures how long the checks take on a large repository, such as a monorepo. Each test writes the time of every
/// check to its output, and asserts that none is longer than a limit. The exception is a copied repository of 100,000
/// files, the worst case: it has no limit, and its test asserts that the checks find nothing wrong.
/// </summary>
/// <remarks>
/// Run them by hand from time to time; README (Build) says how. CI and a plain <c>dotnet test</c> never run them: the
/// tests are explicit, because generating their repositories takes longer than the rest of the suite.
/// <para>
/// The tests with a limit are value tests, not snapshots: their checks run only to be timed, and the results belong to
/// the check tests. The worst case is about the result, so it ends in the snapshot of a healthy repository.
/// </para>
/// <para>
/// Each test has its category on itself, not on the class: a category of the class would add the worst case, which
/// takes minutes, to every run of the others.
/// </para>
/// <para>
/// The class joins <see cref="NonParallelCollectionForPerformanceTests"/> to run alone, because a time taken while
/// other tests run measures them too. <see cref="PerformanceRepositories"/> builds the repositories before a timeout
/// starts.
/// </para>
/// <para>
/// This project cuts libgit2 off from the machine's git config, so the times leave out what a global ignore file costs.
/// libgit2 looks at that file again for every file it is asked about on its own. So on a drive with slow file access it
/// can matter in a repository with many tracked files that are ignored or gone from disk.
/// </para>
/// <para>
/// A check takes no cancellation token, so one that a timeout ended keeps running beside the tests that follow. Do not
/// trust their times then.
/// </para>
/// </remarks>
[Collection(NonParallelCollectionForPerformanceTests.Name)]
public sealed class PerformanceManualTests(PerformanceRepositories repositories, ITestOutputHelper output)
    : IClassFixture<PerformanceRepositories>
{
    /// <summary>
    /// The six checks, in the order <see cref="GitAssert.RunAll()"/> has.
    /// </summary>
    private static readonly (string Name, Func<GitAssert, CheckResult> Run)[] Checks =
    [
        (nameof(GitAssert.NoUntrackedFiles), static git => git.NoUntrackedFiles()),
        (nameof(GitAssert.NoUnstagedChanges), static git => git.NoUnstagedChanges()),
        (nameof(GitAssert.NoConflicts), static git => git.NoConflicts()),
        (nameof(GitAssert.NoOperationInProgress), static git => git.NoOperationInProgress()),
        (nameof(GitAssert.NoTrackedIgnoredFiles), static git => git.NoTrackedIgnoredFiles()),
        (nameof(GitAssert.NoNameClashes), static git => git.NoNameClashes()),
    ];

    /// <summary>
    /// What one check, or one <see cref="GitAssert.RunAll()"/>, may take: the deadline every test here has, so a user
    /// with the same deadline can run any of them on a repository of this size.
    /// </summary>
    private static readonly TimeSpan Limit = TimeSpan.FromMilliseconds(TestTimeouts.DefaultMilliseconds);

    /// <summary>
    /// The same for the 100,000 tracked files, where no check has to read a file: about five times what
    /// <see cref="GitAssert.RunAll()"/> takes on a laptop, so a slower machine passes too.
    /// </summary>
    private static readonly TimeSpan LimitForUnchangedFiles = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How many times as long as <see cref="GitAssert.NoUnstagedChanges"/>, which goes through the same files once, a
    /// check may take. <see cref="GitAssert.NoTrackedIgnoredFiles"/> took 12 times as long when it asked libgit2 about
    /// every file, and a ratio shows that on a fast machine as well as on a slow one.
    /// </summary>
    private const double MaxRatioToNoUnstagedChanges = 6;

    /// <summary>Room for all seven to take <see cref="Limit"/> each.</summary>
    private const int TimeoutMilliseconds = 7 * TestTimeouts.DefaultMilliseconds;

    /// <summary>30 minutes for the worst case. It only ends a hang: the seven take a few minutes on a laptop.</summary>
    private const int WorstCaseTimeoutMilliseconds = 30 * 60 * 1_000;

    // Trigger: A developer runs the checks in a monorepo of 100,000 tracked files, all committed.
    // Behavior: Each check, and RunAll, answers well before a test's usual deadline, and none of them pays for each
    //           file much more than the others do.
    // Assertion: None of the seven takes longer than 10 s, and NoTrackedIgnoredFiles takes at most 6 times as long as
    //            NoUnstagedChanges.
    [Fact(Explicit = true, Timeout = TimeoutMilliseconds)]
    [Trait("Category", TestCategories.Performance)]
    public void EachCheck_HundredThousandTrackedFiles_FinishesWithinLimit()
    {
        // Act
        var (times, _) = MeasureEachCheck(repositories.Healthy);

        // Assert
        times.ShouldAllBe(static time => time.Elapsed <= LimitForUnchangedFiles);
        RatioToNoUnstagedChanges(times, nameof(GitAssert.NoTrackedIgnoredFiles))
            .ShouldBeLessThanOrEqualTo(MaxRatioToNoUnstagedChanges);
    }

    // Trigger: A developer copies the folder of a repository of 10,000 tracked files, or restores it from a backup, and
    //          runs the checks before any git command has refreshed the index.
    // Behavior: libgit2 has to read every file to see that none changed, and the checks write nothing, so each check
    //           pays for that again. Each still answers before a test's usual deadline.
    // Assertion: None of the seven takes longer than 30 s.
    [Fact(Explicit = true, Timeout = TimeoutMilliseconds)]
    [Trait("Category", TestCategories.Performance)]
    public void EachCheck_CopiedRepositoryWithStaleIndex_FinishesWithinLimit()
    {
        // Act
        var (times, _) = MeasureEachCheck(repositories.Copied);

        // Assert
        times.ShouldAllBe(static time => time.Elapsed <= Limit);
    }

    // Trigger: A developer runs the checks in a small repository after `npm install` filled an ignored node_modules with
    //          50,000 files.
    // Behavior: The ignored folder is not walked file by file, so it costs next to nothing.
    // Assertion: None of the seven takes longer than 30 s.
    [Fact(Explicit = true, Timeout = TimeoutMilliseconds)]
    [Trait("Category", TestCategories.Performance)]
    public void EachCheck_FiftyThousandFilesInIgnoredFolder_FinishesWithinLimit()
    {
        // Act
        var (times, _) = MeasureEachCheck(repositories.WithIgnoredFolder);

        // Assert
        times.ShouldAllBe(static time => time.Elapsed <= Limit);
    }

    // Trigger: A tool leaves an ignored .log file beside each of the 10,000 files of a repository, and its .gitignore
    //          files also have a ! rule.
    // Behavior: No folder is ignored as a whole here, so the walk over the disk lists each ignored file on its own. The
    //           checks do not ask libgit2 about each of them again to see whether the ! rule brings it back.
    // Assertion: None of the seven takes longer than 30 s, and NoUntrackedFiles and NoTrackedIgnoredFiles take at most
    //            6 times as long as NoUnstagedChanges.
    [Fact(Explicit = true, Timeout = TimeoutMilliseconds)]
    [Trait("Category", TestCategories.Performance)]
    public void EachCheck_TenThousandIgnoredFilesBesideTrackedOnes_FinishesWithinLimit()
    {
        // Act
        var (times, _) = MeasureEachCheck(repositories.WithIgnoredFiles);

        // Assert
        times.ShouldAllBe(static time => time.Elapsed <= Limit);
        RatioToNoUnstagedChanges(times, nameof(GitAssert.NoUntrackedFiles))
            .ShouldBeLessThanOrEqualTo(MaxRatioToNoUnstagedChanges);
        RatioToNoUnstagedChanges(times, nameof(GitAssert.NoTrackedIgnoredFiles))
            .ShouldBeLessThanOrEqualTo(MaxRatioToNoUnstagedChanges);
    }

    // Trigger: An agent rewrites all 10,000 files of a repository, creates 10,000 more, and stages nothing.
    // Behavior: The checks fail, and building a message about that many files does not make them slow.
    // Assertion: None of the seven takes longer than 30 s.
    [Fact(Explicit = true, Timeout = TimeoutMilliseconds)]
    [Trait("Category", TestCategories.Performance)]
    public void EachCheck_TenThousandUntrackedAndTenThousandModified_FinishesWithinLimit()
    {
        // Act
        var (times, _) = MeasureEachCheck(repositories.WithChanges);

        // Assert
        times.ShouldAllBe(static time => time.Elapsed <= Limit);
    }

    // Trigger: A developer copies the folder of a monorepo of 100,000 tracked files, or restores it from a backup, and
    //          runs the checks before any git command has refreshed the index.
    // Behavior: libgit2 has to read every file to see that none changed. That takes minutes, but the answer is right: a
    //           copy has no changes, so no file is reported as modified. The times are in the output, without a limit.
    // Assertion: RunAll is healthy, as RunAll.IsHealthy.verified.txt holds it: six healthy checks and no files.
    [Fact(Explicit = true, Timeout = WorstCaseTimeoutMilliseconds)]
    [Trait("Category", TestCategories.PerformanceExtreme)]
    public Task RunAll_LargeCopiedRepositoryWithStaleIndex_IsHealthy()
    {
        // Act
        var (_, result) = MeasureEachCheck(repositories.LargeCopy);

        // Assert
        return CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.RunAll), result);
    }

    /// <summary>
    /// Runs the six checks on the repository, one after another, and then <see cref="GitAssert.RunAll()"/>, whose
    /// result it returns beside the seven times.
    /// </summary>
    private (List<(string Name, TimeSpan Elapsed)> Times, RunAllResult Result) MeasureEachCheck(string root)
    {
        var git = GitAssert.Open(root);
        List<(string Name, TimeSpan Elapsed)> times = [];
        foreach (var (name, run) in Checks)
        {
            Measure(name, () => run(git), times);
        }

        var result = Measure(nameof(GitAssert.RunAll), git.RunAll, times);
        return (times, result);
    }

    /// <summary>
    /// Adds the time of one call to <paramref name="times"/>, and writes it to the test output at once, so a run that
    /// ends at its timeout still shows the calls that finished.
    /// </summary>
    private TResult Measure<TResult>(string name, Func<TResult> run, List<(string Name, TimeSpan Elapsed)> times)
    {
        var start = Stopwatch.GetTimestamp();
        var result = run();
        var elapsed = Stopwatch.GetElapsedTime(start);

        times.Add((name, elapsed));
        output.WriteLine(
            string.Create(CultureInfo.InvariantCulture, $"{name,-22}{elapsed.TotalMilliseconds,8:N0} ms"));
        return result;
    }

    private static double RatioToNoUnstagedChanges(List<(string Name, TimeSpan Elapsed)> times, string check)
    {
        return TimeOf(check) / TimeOf(nameof(GitAssert.NoUnstagedChanges));

        TimeSpan TimeOf(string name)
        {
            return times.Single(time => string.Equals(time.Name, name, StringComparison.Ordinal)).Elapsed;
        }
    }
}
