using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;

namespace GitAssertions.Benchmarks;

/// <summary>
/// The two checks that need the ignore rules, and <see cref="GitAssert.RunAll()"/>, on repositories where they have more
/// to do than on the plain ones of <see cref="CheckBenchmarks"/>. A shortcut in the library that helps those can cost a
/// lot here.
/// </summary>
[MemoryDiagnoser]
[MedianColumn]
[SimpleJob(
    RunStrategy.Monitoring, warmupCount: Repetitions.WarmUp, iterationCount: Repetitions.Measured, id: "WarmedUp")]
public class UnusualRepositoryBenchmarks
{
    private GitAssert _git = null!;

    /// <summary>Which repository. <see cref="BenchmarkRepositories"/> says what is unusual about each.</summary>
    [Params(
        BenchmarkRepositories.FolderBroughtBack, BenchmarkRepositories.OnlyNamedFiles,
        BenchmarkRepositories.SparseCheckout, BenchmarkRepositories.StaleIndex)]
    public string Repository { get; set; } = "";

    [GlobalSetup]
    public void OpenRepository()
    {
        _git = GitAssert.Open(BenchmarkRepositories.PathOf(Repository));
    }

    [Benchmark]
    public CheckResult NoUntrackedFiles()
    {
        return _git.NoUntrackedFiles();
    }

    [Benchmark]
    public CheckResult NoTrackedIgnoredFiles()
    {
        return _git.NoTrackedIgnoredFiles();
    }

    [Benchmark]
    public RunAllResult RunAll()
    {
        return _git.RunAll();
    }
}
