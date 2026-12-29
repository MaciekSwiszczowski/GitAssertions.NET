using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;

namespace GitAssertions.Benchmarks;

/// <summary>
/// The two checks that read ignore rules, on 10,000 tracked files with a <c>!</c> rule in each of 100 nested
/// <c>.gitignore</c> files. A <c>!</c> rule takes a path back from an earlier rule. Next to the same rows of
/// <see cref="CheckBenchmarks"/>, whose repository differs only in those rules, it shows what a check pays to give back
/// the <c>!</c> rules that libgit2 drops and git keeps.
/// </summary>
[MemoryDiagnoser]
[MedianColumn]
[SimpleJob(
    RunStrategy.Monitoring, warmupCount: Repetitions.WarmUp, iterationCount: Repetitions.Measured, id: "WarmedUp")]
public class NegatedRuleBenchmarks
{
    private GitAssert _git = null!;

    [GlobalSetup]
    public void OpenRepository()
    {
        _git = GitAssert.Open(BenchmarkRepositories.WithNegatedRules);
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
}
