using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Engines;

namespace GitAssertions.Benchmarks;

/// <summary>
/// What a call of <see cref="GitCli"/> costs, with the real git: one at a time, and eight at once, as tests that run in
/// parallel make them. A suite that builds its repositories with git makes hundreds, so a few milliseconds more in each
/// slow all of it down. Run it before and after a change of how <see cref="GitCli"/> starts git or reads its output.
/// </summary>
/// <remarks>
/// Measured twice, like <see cref="CheckBenchmarks"/>: warmed up, and as the first call of a process, in which
/// <see cref="GitCli"/> also finds git and checks its version. Read the median, as there.
/// <para>
/// On Windows, run it from PowerShell or cmd, not from Git Bash. Git Bash puts the folder of the real git first on PATH,
/// so there a <see cref="GitCli"/> that starts Git for Windows' launcher again would look as fast as one that does not.
/// </para>
/// <para>
/// The command is <c>git status</c> on the small repository, the one docs/tasks.md measures in T11.6 and T11.7. Most of
/// its time is the start of the process, which is what <see cref="GitCli"/> can change. A new version of git moves the
/// times too, and the reports do not name it, so note it beside a run worth keeping.
/// </para>
/// </remarks>
[MemoryDiagnoser]
[MedianColumn]
[MaxIterationCount(BenchmarkRepositories.MaxIterations)]
[HideColumns(
    Column.InvocationCount, Column.IterationCount, Column.LaunchCount, Column.MaxIterationCount, Column.RunStrategy,
    Column.UnrollFactor, Column.WarmupCount)]
[SimpleJob(id: "WarmedUp")]
[SimpleJob(
    RunStrategy.ColdStart, launchCount: 10, warmupCount: 0, iterationCount: 1, invocationCount: 1, id: "FirstCall")]
public class GitCliBenchmarks
{
    private const int Calls = 8;

    /// <summary>Every call needs one. No commit is made here, so nothing is signed with it.</summary>
    private static readonly GitSignature Signature =
        new("GitAssertions Benchmarks", "benchmarks@gitassertions.invalid", DateTimeOffset.UnixEpoch);

    private string _root = "";

    /// <summary>It must not call <see cref="GitCli"/>: the first call has to be the first of the process.</summary>
    [GlobalSetup]
    public void FindRepository()
    {
        _root = BenchmarkRepositories.WithTrackedFiles(BenchmarkRepositories.Small);
    }

    [Benchmark]
    public Task<string> OneCallAsync()
    {
        return GitCli.RunAsync(_root, ["status", "--porcelain"], Signature, CancellationToken.None);
    }

    [Benchmark]
    public Task<string[]> EightCallsAtOnceAsync()
    {
        var calls = new Task<string>[Calls];
        for (var call = 0; call < Calls; call++)
        {
            // Starting a process blocks the thread that starts it, so without Task.Run the eight would start one after
            // another, and not at once as from eight tests.
            calls[call] = Task.Run(OneCallAsync);
        }

        return Task.WhenAll(calls);
    }
}
