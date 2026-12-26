using BenchmarkDotNet.Attributes;

namespace GitAssertions.Benchmarks;

/// <summary>
/// The two checks that read ignore rules, on 10,000 tracked files with a <c>!</c> rule in each of 100 nested
/// <c>.gitignore</c> files. Next to the same rows of <see cref="CheckBenchmarks"/>, whose repository differs only in
/// those rules, it shows what T9.22 (docs/tasks.md) costs once it gives back the rules libgit2 drops. Until then the
/// rows are the same.
/// </summary>
[MemoryDiagnoser]
[MaxIterationCount(BenchmarkRepositories.MaxIterations)]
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
