using System.Globalization;

using GitAssertions.Tests.Infrastructure;

using LibGit2Sharp;

namespace GitAssertions.Benchmarks;

/// <summary>
/// The repositories the benchmarks read. The host process generates them once, before the first benchmark, because
/// BenchmarkDotNet starts a new process for each benchmark, and several for each one that measures a first call.
/// </summary>
internal static class BenchmarkRepositories
{
    /// <summary>The tracked files of the small repository, about the size of this one.</summary>
    public const int Small = 200;

    /// <summary>The tracked files of the large repository, between EF Core's 6,500 and ASP.NET Core's 18,000.</summary>
    public const int Large = 10_000;

    /// <summary>A folder in the root of the repositories that <see cref="WithTrackedFiles"/> names.</summary>
    public const string OneFolder = "folder-0/";

    /// <summary>
    /// <see cref="Large"/> tracked files, and a folder that a <c>!</c> rule brings back from an earlier rule. libgit2
    /// drops the <c>!</c> rule and takes the folder for ignored, so a check has to look into it on its own.
    /// </summary>
    public const string FolderBroughtBack = "folder-brought-back";

    /// <summary>
    /// <see cref="Large"/> tracked files, with rules that ignore everything and then bring the wanted kinds of files
    /// back. So every tracked file matches an ignore rule, and none is ignored.
    /// </summary>
    public const string OnlyNamedFiles = "only-named-files";

    /// <summary>
    /// <see cref="Large"/> tracked files, of which a sparse checkout left out nine of ten: the index holds them, and the
    /// disk does not. It is the one repository here that is not healthy: libgit2 takes the files for deleted, so
    /// NoUnstagedChanges reports them, and <see cref="GitAssert.RunAll()"/> writes a long message.
    /// </summary>
    public const string SparseCheckout = "sparse-checkout";

    /// <summary>
    /// 1,000 tracked files whose time is not the one in the index, as after copying a repository. libgit2 has to read
    /// each of them to see that it did not change, in every call, because the library never writes the index.
    /// </summary>
    public const string StaleIndex = "stale-index";

    /// <summary>
    /// Two rules, of which libgit2 throws the second one away, because it does not see that it negates the first. The
    /// checks give such a rule back, and a repository with these two shows what that costs.
    /// </summary>
    private const string RulesLibGit2Drops = $"[Bb]in/{LineBreak.Lf}!/tools/bin/{LineBreak.Lf}";

    private const string RulesForNamedFiles =
        $"*{LineBreak.Lf}!*/{LineBreak.Lf}!*.cs{LineBreak.Lf}!.gitignore{LineBreak.Lf}";

    private const string NegatedRulesFolder = "negated-rules";

    private const string FolderVariable = "GITASSERTIONS_BENCHMARK_REPOSITORIES";

    private static readonly GitSignature Signature =
        new("GitAssertions Benchmarks", "benchmarks@gitassertions.invalid", DateTimeOffset.UnixEpoch);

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
        await CreateUnusualAsync().ConfigureAwait(false);

        // What BenchmarkConfig does for the benchmark processes. This one measures nothing, so libgit2 may load here.
        GlobalSettings.SetConfigSearchPaths(ConfigurationLevel.Global, []);
        GlobalSettings.SetConfigSearchPaths(ConfigurationLevel.Xdg, []);
        foreach (var root in Directory.EnumerateDirectories(folder).Except([PathOf(SparseCheckout)], StringComparer.Ordinal))
        {
            RequireHealthy(root);
        }
    }

    /// <summary>The folder of a repository that <see cref="CreateAsync"/> generated.</summary>
    public static string PathOf(string name)
    {
        var folder = Environment.GetEnvironmentVariable(FolderVariable)
            ?? throw new InvalidOperationException(
                $"{FolderVariable} is not set. Run the benchmarks through the project's own Main, which generates the "
                + "repositories and sets it.");
        return Path.Combine(folder, name);
    }

    private static async Task CreateUnusualAsync()
    {
        foreach (var name in new[] { FolderBroughtBack, OnlyNamedFiles, SparseCheckout })
        {
            await GeneratedRepository.CreateAsync(
                PathOf(name), foldersPerLevel: 10, filesPerFolder: 10, CancellationToken.None)
                .ConfigureAwait(false);
        }

        var tools = Directory.CreateDirectory(Path.Combine(PathOf(FolderBroughtBack), "tools", "bin"));
        await File.WriteAllTextAsync(Path.Combine(tools.FullName, "build.cs"), GeneratedRepository.Line)
            .ConfigureAwait(false);
        await SetRootRulesAsync(FolderBroughtBack, RulesLibGit2Drops).ConfigureAwait(false);
        await SetRootRulesAsync(OnlyNamedFiles, RulesForNamedFiles).ConfigureAwait(false);
        await RunGitAsync(SparseCheckout, "sparse-checkout", "set", "folder-0").ConfigureAwait(false);

        await GeneratedRepository.CreateAsync(
            PathOf(StaleIndex), foldersPerLevel: 5, filesPerFolder: 8, CancellationToken.None)
            .ConfigureAwait(false);
        foreach (var file in Directory.EnumerateFiles(
            PathOf(StaleIndex), GeneratedRepository.FilePattern, SearchOption.AllDirectories))
        {
            File.SetLastWriteTimeUtc(file, DateTime.UnixEpoch);
        }
    }

    /// <summary>Replaces the <c>.gitignore</c> in the root, and stages it with every file it lets through.</summary>
    private static async Task SetRootRulesAsync(string name, string rules)
    {
        await File.WriteAllTextAsync(Path.Combine(PathOf(name), ".gitignore"), rules).ConfigureAwait(false);
        await RunGitAsync(name, "add", "-A").ConfigureAwait(false);
    }

    private static Task<string> RunGitAsync(string name, params string[] arguments)
    {
        return GitCli.RunAsync(PathOf(name), arguments, Signature, TimeSpan.FromMinutes(1), CancellationToken.None);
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
}
