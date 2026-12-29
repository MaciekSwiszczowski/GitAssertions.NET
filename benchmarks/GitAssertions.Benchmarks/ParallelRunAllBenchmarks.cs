using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;

namespace GitAssertions.Benchmarks;

/// <summary>
/// Eight <see cref="GitAssert.RunAll()"/> calls at once, as test classes that run in parallel make them. Next to
/// <see cref="CheckBenchmarks.RunAll"/> it shows how much the calls hold each other up: on a machine with a core for
/// each, eight should take little longer than one.
/// </summary>
/// <remarks>
/// The library itself takes no lock, so a call that waits, waits inside libgit2 or in the system below it.
/// <para>
/// It runs on the small repository only. The large one showed the same, and took a third of the time of the whole run.
/// </para>
/// </remarks>
[MemoryDiagnoser]
[MedianColumn]
[SimpleJob(
    RunStrategy.Monitoring, warmupCount: Repetitions.WarmUp, iterationCount: Repetitions.Measured, id: "WarmedUp")]
public class ParallelRunAllBenchmarks
{
    private const int Calls = 8;

    private GitAssert _git = null!;

    [GlobalSetup]
    public void OpenRepository()
    {
        _git = GitAssert.Open(BenchmarkRepositories.WithTrackedFiles(BenchmarkRepositories.Small));
    }

    [Benchmark]
    public Task<RunAllResult[]> EightRunAllAtOnceAsync()
    {
        var calls = new Task<RunAllResult>[Calls];
        for (var call = 0; call < Calls; call++)
        {
            // A thread of its own for each call: the thread pool starts with one thread per core and adds more only
            // slowly, so on a smaller machine some calls would wait for a thread and not for each other.
            calls[call] = Task.Factory.StartNew(
                _git.RunAll, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        return Task.WhenAll(calls);
    }
}
