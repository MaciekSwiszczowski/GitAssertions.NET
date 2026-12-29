using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Engines;

namespace GitAssertions.Benchmarks;

/// <summary>
/// <see cref="GitAssert.RunAll()"/> on clones of two large public repositories, microsoft/vscode with 22,000 files and
/// dotnet/runtime with 58,000. Their ignore rules and folders are what people write, and not what
/// <see cref="BenchmarkRepositories"/> generates.
/// </summary>
/// <remarks>
/// It downloads nothing. The clones are those that <c>RealRepositoriesManualTests</c> in GitAssertions.Tests makes, in
/// the folder that <see cref="FolderVariable"/> names (README, Build). Without the variable these benchmarks are left
/// out.
/// <para>
/// The clones need not be healthy: a real repository can track a file that its own rules ignore. The time to write that
/// message is then part of the result.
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
public class RealRepositoryBenchmarks
{
    /// <summary>The variable that <c>RealRepositoriesManualTests</c> reads too.</summary>
    private const string FolderVariable = "GITASSERTIONS_REAL_REPOSITORIES";

    private GitAssert _git = null!;

    private RunAllOptions _oneFolder = null!;

    /// <summary>Whether the folder with the clones is named, so that these benchmarks can run.</summary>
    internal static bool CanRun => ClonesFolder is not null;

    /// <summary>The folder of the clone.</summary>
    [Params("microsoft-vscode", "dotnet-runtime")]
    public string Repository { get; set; } = "";

    private static string? ClonesFolder => Environment.GetEnvironmentVariable(FolderVariable);

    [GlobalSetup]
    public void OpenRepository()
    {
        _git = GitAssert.Open(Path.Combine(ClonesFolder!, Repository));
        _oneFolder = new RunAllOptions
        {
            Folders = [Repository is "dotnet-runtime" ? "src/libraries/System.Text.Json/" : "src/vs/editor/"],
        };
    }

    [Benchmark]
    public RunAllResult RunAll()
    {
        return _git.RunAll();
    }

    /// <summary>
    /// What <see cref="RunAll"/> takes when it is limited to the folder of one team, as an owner of a large repository
    /// may do. Compare it with that row.
    /// </summary>
    [Benchmark]
    public RunAllResult RunAllInOneFolder()
    {
        return _git.RunAll(_oneFolder);
    }
}
