using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Engines;

namespace GitAssertions.Benchmarks;

/// <summary>
/// <see cref="GitAssert.Open"/>, each check, and <see cref="GitAssert.RunAll()"/> on a healthy repository, measured
/// twice: warmed up (the <c>WarmedUp</c> job), and as the first call of a process (<c>FirstCall</c>), which is what a
/// test run pays. That job starts a few processes and takes one time in each. Read the medians: one call that the
/// machine held up moves the mean far (<see cref="Repetitions"/>).
/// </summary>
/// <remarks>
/// The first call of a check is the first after <see cref="GitAssert.Open"/>, which every caller needs and which has
/// loaded libgit2 by then. The row that holds everything a test run pays is <see cref="OpenAndRunAll"/>.
/// <para>
/// Compare only times taken on one machine. The user's git config is left out of them (<see cref="BenchmarkConfig"/>).
/// </para>
/// </remarks>
[MemoryDiagnoser]
[MedianColumn]
[HideColumns(
    Column.InvocationCount, Column.IterationCount, Column.LaunchCount, Column.RunStrategy, Column.UnrollFactor,
    Column.WarmupCount)]
[SimpleJob(
    RunStrategy.Monitoring, warmupCount: Repetitions.WarmUp, iterationCount: Repetitions.Measured, id: "WarmedUp")]
[SimpleJob(
    RunStrategy.ColdStart, launchCount: Repetitions.FirstCallProcesses, warmupCount: 0, iterationCount: 1,
    invocationCount: 1, id: "FirstCall")]
public class CheckBenchmarks
{
    private static readonly RunAllOptions OneFolder = new() { Folders = [BenchmarkRepositories.OneFolder] };

    private string _root = "";

    private GitAssert _git = null!;

    [Params(BenchmarkRepositories.Small, BenchmarkRepositories.Large)]
    public int TrackedFiles { get; set; }

    /// <summary>
    /// For the benchmarks that open the repository themselves. It must not call the library: their first call has to
    /// be the first of the process.
    /// </summary>
    [GlobalSetup(Targets = [nameof(Open), nameof(OpenAndRunAll)])]
    public void FindRepository()
    {
        _root = BenchmarkRepositories.WithTrackedFiles(TrackedFiles);
    }

    [GlobalSetup]
    public void OpenRepository()
    {
        FindRepository();
        _git = GitAssert.Open(_root);
    }

    [Benchmark]
    public GitAssert Open()
    {
        return GitAssert.Open(_root);
    }

    [Benchmark]
    public CheckResult NoUntrackedFiles()
    {
        return _git.NoUntrackedFiles();
    }

    [Benchmark]
    public CheckResult NoUnstagedChanges()
    {
        return _git.NoUnstagedChanges();
    }

    [Benchmark]
    public CheckResult NoConflicts()
    {
        return _git.NoConflicts();
    }

    [Benchmark]
    public CheckResult NoOperationInProgress()
    {
        return _git.NoOperationInProgress();
    }

    [Benchmark]
    public CheckResult NoTrackedIgnoredFiles()
    {
        return _git.NoTrackedIgnoredFiles();
    }

    [Benchmark]
    public CheckResult NoNameClashes()
    {
        return _git.NoNameClashes();
    }

    [Benchmark]
    public RunAllResult RunAll()
    {
        return _git.RunAll();
    }

    /// <summary>
    /// What <see cref="RunAll"/> takes when it is limited to one of the folders in the root, with about a tenth of the
    /// files. Compare it with that row.
    /// </summary>
    [Benchmark]
    public RunAllResult RunAllInOneFolder()
    {
        return _git.RunAll(OneFolder);
    }

    /// <summary>
    /// What a test that checks its repository pays. A goal for the library's speed is set in this figure.
    /// </summary>
    [Benchmark]
    public RunAllResult OpenAndRunAll()
    {
        return GitAssert.Open(_root).RunAll();
    }
}
