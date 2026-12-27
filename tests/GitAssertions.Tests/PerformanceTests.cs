using System.Diagnostics;
using System.Globalization;

using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests;

/// <summary>
/// Measures how long the checks take on a large repository, such as a monorepo. Each test writes the time of every
/// check to its output, and asserts only that none is longer than <see cref="Limit"/>.
/// </summary>
/// <remarks>
/// Run them by hand from time to time; README (Build) says how. CI and a plain <c>dotnet test</c> never run them: the
/// tests are explicit, because generating their repositories takes longer than the rest of the suite.
/// <para>
/// These are value tests, not snapshots: the checks run only to be timed, and their results belong to the check tests.
/// </para>
/// <para>
/// The class joins <see cref="NonParallelCollectionForPerformanceTests"/> to run alone, because a time taken while
/// other tests run measures them too. <see cref="PerformanceRepositories"/> builds the repositories before a timeout
/// starts.
/// </para>
/// <para>
/// This project cuts libgit2 off from the machine's git config, so the times leave out what a global ignore file costs.
/// On a drive with slow file access, one made NoTrackedIgnoredFiles take four times as long.
/// </para>
/// <para>
/// A check takes no cancellation token, so one that a timeout ended keeps running beside the tests that follow. Do not
/// trust their times then.
/// </para>
/// </remarks>
[Collection(NonParallelCollectionForPerformanceTests.Name)]
[Trait("Category", TestCategories.Performance)]
public sealed class PerformanceTests(PerformanceRepositories repositories, ITestOutputHelper output)
    : IClassFixture<PerformanceRepositories>
{
    /// <summary>The five checks and <see cref="GitAssert.RunAll"/>, in the order <see cref="GitAssert.RunAll"/> has.</summary>
    private static readonly (string Name, Action<GitAssert> Run)[] Checks =
    [
        (nameof(GitAssert.NoUntrackedFiles), static git => git.NoUntrackedFiles()),
        (nameof(GitAssert.NoUnstagedChanges), static git => git.NoUnstagedChanges()),
        (nameof(GitAssert.NoConflicts), static git => git.NoConflicts()),
        (nameof(GitAssert.NoOperationInProgress), static git => git.NoOperationInProgress()),
        (nameof(GitAssert.NoTrackedIgnoredFiles), static git => git.NoTrackedIgnoredFiles()),
        (nameof(GitAssert.RunAll), static git => git.RunAll()),
    ];

    /// <summary>
    /// What one check, or one <see cref="GitAssert.RunAll"/>, may take: the deadline every test here has, so a user
    /// with the same deadline can run any of them on a repository of this size.
    /// </summary>
    private static readonly TimeSpan Limit = TimeSpan.FromMilliseconds(TestTimeouts.DefaultMilliseconds);

    /// <summary>Room for all six to take <see cref="Limit"/> each.</summary>
    private const int TimeoutMilliseconds = 6 * TestTimeouts.DefaultMilliseconds;

    // Trigger: A developer runs the checks in a monorepo of 100,000 tracked files, all committed.
    // Behavior: Each check, and RunAll, answers before a test's usual deadline.
    // Assertion: None of the six takes longer than 30 s.
    [Fact(Explicit = true, Timeout = TimeoutMilliseconds)]
    public void EachCheck_HundredThousandTrackedFiles_FinishesWithinLimit()
    {
        // Act
        var times = MeasureEachCheck(repositories.Healthy);

        // Assert
        times.ShouldAllBe(static time => time.Elapsed <= Limit);
    }

    // Trigger: A developer copies the folder of a repository of 10,000 tracked files, or restores it from a backup, and
    //          runs the checks before any git command has refreshed the index.
    // Behavior: libgit2 has to read every file to see that none changed, and the checks write nothing, so each check
    //           pays for that again. Each still answers before a test's usual deadline.
    // Assertion: None of the six takes longer than 30 s.
    [Fact(Explicit = true, Timeout = TimeoutMilliseconds)]
    public void EachCheck_CopiedRepositoryWithStaleIndex_FinishesWithinLimit()
    {
        // Act
        var times = MeasureEachCheck(repositories.Copied);

        // Assert
        times.ShouldAllBe(static time => time.Elapsed <= Limit);
    }

    // Trigger: A developer runs the checks in a small repository after `npm install` filled an ignored node_modules with
    //          50,000 files.
    // Behavior: The ignored folder is not walked file by file, so it costs next to nothing.
    // Assertion: None of the six takes longer than 30 s.
    [Fact(Explicit = true, Timeout = TimeoutMilliseconds)]
    public void EachCheck_FiftyThousandFilesInIgnoredFolder_FinishesWithinLimit()
    {
        // Act
        var times = MeasureEachCheck(repositories.WithIgnoredFolder);

        // Assert
        times.ShouldAllBe(static time => time.Elapsed <= Limit);
    }

    // Trigger: An agent rewrites all 10,000 files of a repository, creates 10,000 more, and stages nothing.
    // Behavior: The checks fail, and building a message about that many files does not make them slow.
    // Assertion: None of the six takes longer than 30 s.
    [Fact(Explicit = true, Timeout = TimeoutMilliseconds)]
    public void EachCheck_TenThousandUntrackedAndTenThousandModified_FinishesWithinLimit()
    {
        // Act
        var times = MeasureEachCheck(repositories.WithChanges);

        // Assert
        times.ShouldAllBe(static time => time.Elapsed <= Limit);
    }

    /// <summary>
    /// Runs the six on the repository, one after another, and writes each time to the test output as soon as it is
    /// taken, so a run that ends at its timeout still shows the ones that finished.
    /// </summary>
    private List<(string Name, TimeSpan Elapsed)> MeasureEachCheck(string root)
    {
        var git = GitAssert.Open(root);
        List<(string Name, TimeSpan Elapsed)> times = [];
        foreach (var (name, run) in Checks)
        {
            var start = Stopwatch.GetTimestamp();
            run(git);
            var elapsed = Stopwatch.GetElapsedTime(start);

            times.Add((name, elapsed));
            output.WriteLine(
                string.Create(CultureInfo.InvariantCulture, $"{name,-22}{elapsed.TotalMilliseconds,8:N0} ms"));
        }

        return times;
    }
}
