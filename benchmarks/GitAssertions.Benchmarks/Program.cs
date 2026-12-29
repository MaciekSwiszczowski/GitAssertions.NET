using BenchmarkDotNet.Running;

using GitAssertions.Benchmarks;

using Meziantou.Framework;

// Only BenchmarkDotNet's host process comes through here. Each benchmark runs in a process of its own, which finds the
// repositories through an environment variable it inherits.
using var folder = TemporaryDirectory.Create();
await BenchmarkRepositories.CreateAsync(folder.FullPath).ConfigureAwait(false);

Type[] benchmarks =
[
    typeof(CheckBenchmarks), typeof(NegatedRuleBenchmarks), typeof(UnusualRepositoryBenchmarks),
    typeof(ParallelRunAllBenchmarks), typeof(GitCliBenchmarks),
    .. RealRepositoryBenchmarks.CanRun ? [typeof(RealRepositoryBenchmarks)] : Type.EmptyTypes,
];
await BenchmarkSwitcher.FromTypes(benchmarks)
    .RunAsync(args, BenchmarkConfig.Create())
    .ConfigureAwait(false);
