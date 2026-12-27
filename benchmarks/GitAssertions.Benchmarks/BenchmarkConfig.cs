using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;

namespace GitAssertions.Benchmarks;

/// <summary>
/// BenchmarkDotNet's default configuration, with every benchmark process cut off from the user's git config and global
/// ignore file, so the times depend on neither. A global ignore file on a drive with slow file access made
/// <see cref="CheckBenchmarks.NoTrackedIgnoredFiles"/> four times as slow, when the check still asked libgit2 about
/// every tracked file on its own.
/// </summary>
/// <remarks>
/// libgit2 finds those files through environment variables, so it finds none when each names a folder that does not
/// exist. The tests instead turn the search paths off in libgit2 itself (LibGit2Isolation), which would load it before
/// the first call that <see cref="CheckBenchmarks.Open"/> measures. Git's system-wide config, such as Git for Windows'
/// own, is still read: no variable names its place.
/// </remarks>
internal static class BenchmarkConfig
{
    /// <summary>
    /// A fixed name, and not a temporary folder, because BenchmarkDotNet prints the variables in its reports, and those
    /// are committed (Results). A temporary folder has a new name in every run, and often the user's name in its path.
    /// </summary>
    private const string MissingFolder = "/no-user-git-config";

    /// <summary>The variables libgit2 reads. Linux and macOS have the first two only.</summary>
    private static readonly string[] UserFolderVariables =
        ["HOME", "XDG_CONFIG_HOME", "USERPROFILE", "HOMEDRIVE", "HOMEPATH", "APPDATA", "LOCALAPPDATA"];

    public static IConfig Create()
    {
        // A mutator changes the jobs the benchmarks declare instead of adding one. The variables are set for the
        // benchmark processes only: the build that BenchmarkDotNet starts needs the real ones to find its packages.
        var isolation = Job.Default
            .WithEnvironmentVariables(
                [.. UserFolderVariables.Select(static name => new EnvironmentVariable(name, MissingFolder))])
            .AsMutator();

        return DefaultConfig.Instance.AddJob(isolation);
    }
}
