using System.Globalization;

using GitAssertions.Tests.Infrastructure;

using LibGit2Sharp;

namespace GitAssertions.Benchmarks;

/// <summary>
/// The repositories the benchmarks read. The host process generates them once, before the first benchmark, because
/// BenchmarkDotNet starts a new process for each benchmark, and ten for each one that measures a first call.
/// </summary>
internal static class BenchmarkRepositories
{
    /// <summary>The tracked files of the small repository, about the size of this one.</summary>
    public const int Small = 200;

    /// <summary>The tracked files of the large repository, between EF Core's 6,500 and ASP.NET Core's 18,000.</summary>
    public const int Large = 10_000;

    /// <summary>
    /// The most times BenchmarkDotNet measures one benchmark. Its own limit is 100, and it goes far past 20 here,
    /// because file access is never steady, for hardly a better answer.
    /// </summary>
    public const int MaxIterations = 20;

    /// <summary>
    /// The example of docs/specification.md, Ignore rules. libgit2 throws the second one away, because it does not see
    /// that it negates the first, so this is the repository that pays for giving dropped rules back.
    /// </summary>
    private const string RulesLibGit2Drops = $"[Bb]in/{LineBreak.Lf}!/tools/bin/{LineBreak.Lf}";

    private const string NegatedRulesFolder = "negated-rules";

    private const string FolderVariable = "GITASSERTIONS_BENCHMARK_REPOSITORIES";

    /// <summary>
    /// <see cref="Large"/> tracked files again, with a <c>!</c> rule in each of the 100 nested <c>.gitignore</c> files.
    /// </summary>
    public static string WithNegatedRules => PathOf(NegatedRulesFolder);

    public static string WithTrackedFiles(int count)
    {
        return PathOf(FolderName(count));
    }

    /// <summary>
    /// Generates the repositories in <paramref name="folder"/>, which the caller deletes, and names the folder in an
    /// environment variable that the benchmark processes inherit.
    /// </summary>
    public static async Task CreateAsync(string folder)
    {
        Environment.SetEnvironmentVariable(FolderVariable, folder);

        await GeneratedRepository.CreateAsync(
            WithTrackedFiles(Small), foldersPerLevel: 2, filesPerFolder: 25, CancellationToken.None)
            .ConfigureAwait(false);
        await GeneratedRepository.CreateAsync(
            WithTrackedFiles(Large), foldersPerLevel: 10, filesPerFolder: 10, CancellationToken.None)
            .ConfigureAwait(false);
        await GeneratedRepository.CreateAsync(
            WithNegatedRules, foldersPerLevel: 10, filesPerFolder: 10, CancellationToken.None, RulesLibGit2Drops)
            .ConfigureAwait(false);

        // What BenchmarkConfig does for the benchmark processes. This one measures nothing, so libgit2 may load here.
        GlobalSettings.SetConfigSearchPaths(ConfigurationLevel.Global, []);
        GlobalSettings.SetConfigSearchPaths(ConfigurationLevel.Xdg, []);
        foreach (var root in new[] { WithTrackedFiles(Small), WithTrackedFiles(Large), WithNegatedRules })
        {
            RequireHealthy(root);
        }
    }

    /// <summary>
    /// The benchmarks still read this machine's system-wide git config (see <see cref="BenchmarkConfig"/>). A setting
    /// there that makes a check fail would have them measure the building of a message instead.
    /// </summary>
    private static void RequireHealthy(string root)
    {
        var result = GitAssert.Open(root).RunAll();
        if (!result.IsHealthy)
        {
            throw new InvalidOperationException(
                "The benchmarks need healthy repositories, and this machine's system Git config makes a generated one fail."
                + $"{Environment.NewLine}{result.Message}");
        }
    }

    private static string FolderName(int trackedFiles)
    {
        return trackedFiles.ToString(CultureInfo.InvariantCulture);
    }

    private static string PathOf(string name)
    {
        var folder = Environment.GetEnvironmentVariable(FolderVariable)
            ?? throw new InvalidOperationException(
                $"{FolderVariable} is not set. Run the benchmarks through the project's own Main, which generates the "
                + "repositories and sets it.");
        return Path.Combine(folder, name);
    }
}
