using System.Diagnostics;

namespace GitAssertions.Logging;

/// <summary>
/// Runs every check of <see cref="GitAssert"/> on one repository, and writes the run to a log on this machine. The log
/// is for a person who looks back over weeks of runs, for one that crashed, took far too long, or failed for no good
/// reason.
/// </summary>
/// <remarks>
/// It takes the place of <c>GitAssert.Open(repoPath).RunAll()</c> in a test, and returns the same result:
/// <code>
/// RunAllResult all = LoggedGitAssert.RunAll(repoPath);
/// Assert.True(all.IsHealthy, all.Message);
/// </code>
/// <list type="bullet">
/// <item>Every repository and every test process of the user writes to the same log: a file for each day,
/// <c>GitAssertions/runs-&lt;date&gt;.log</c>, in the user's local app data (<c>%LOCALAPPDATA%</c> on Windows,
/// <c>~/.local/share</c> on Linux). A file is kept for 62 days.</item>
/// <item>A run writes two entries, <c>started</c> and then <c>finished</c>, or <c>failed</c> when it threw. A
/// <c>started</c> alone means that the process ended during the run: libgit2, which reads the repository, is native
/// code, and a crash in it cannot be caught.</item>
/// <item>The log holds paths and file names, never the content of a file.</item>
/// <item>A log that cannot be written changes nothing: the run returns its result, or throws, as it would without
/// one.</item>
/// </list>
/// </remarks>
public static class LoggedGitAssert
{
    private const long BytesPerKilobyte = 1024;

    /// <summary>
    /// Opens the repository, runs every check, and writes the run to the log. The result, and what it throws, are those
    /// of <see cref="GitAssert.Open"/> and <see cref="GitAssert.RunAll()"/>.
    /// </summary>
    /// <param name="repoPath">The root folder of the repository, the one that contains <c>.git</c>.</param>
    /// <inheritdoc cref="RunAll(string, RunAllOptions)" path="/exception"/>
    public static RunAllResult RunAll(string repoPath)
    {
        return RunAll(repoPath, new RunAllOptions());
    }

    /// <summary>
    /// Does what <see cref="RunAll(string)"/> does, with the options of <see cref="GitAssert.RunAll(RunAllOptions)"/>.
    /// </summary>
    /// <param name="repoPath">The root folder of the repository, the one that contains <c>.git</c>.</param>
    /// <param name="options">What to do differently, such as the checks to skip.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="repoPath"/> is null or blank, which is not logged, because there is no run yet. Or it holds no
    /// Git repository, or a bare one, or <see cref="RunAllOptions.MustBeIgnored"/> holds a blank path, or
    /// <see cref="RunAllOptions.Folders"/> names a folder that the repository does not have.
    /// </exception>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is null. This is not logged either.</exception>
    /// <exception cref="InvalidOperationException">The repository cannot be read.</exception>
    public static RunAllResult RunAll(string repoPath, RunAllOptions options)
    {
        return RunAll(repoPath, options, RunLog.DefaultFolder);
    }

    /// <summary>
    /// The run, with its log in <paramref name="logFolder"/>. The tests give a folder of their own, so they never write
    /// to the log of the machine.
    /// </summary>
    internal static RunAllResult RunAll(string repoPath, RunAllOptions options, string logFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repoPath);
        ArgumentNullException.ThrowIfNull(options);

        // One spelling for one repository, so that all its runs are found by the same text.
        var repo = Path.TrimEndingDirectorySeparator(Path.GetFullPath(repoPath));

        using var log = new RunLog(logFolder);

        // Before the run, not with its end: this entry is all that is left of a run that takes the process down.
        var started = RunLogEntry.Started(repo);
        log.Write(started);

        var start = Stopwatch.GetTimestamp();
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        RunAllResult result;
        try
        {
            // The path as the caller wrote it, because Open quotes it in its exceptions.
            result = GitAssert.Open(repoPath).RunAll(options);
        }
        catch (Exception exception)
        {
            log.Write(Ended().Failed(exception));
            throw;
        }

        log.Write(Ended().Finished(result));
        return result;

        // The branch comes last, and after the run: reading it opens the repository once more, and must count neither
        // in the time nor in the memory. Thread memory is enough, because the checks run on the caller's thread.
        RunLogEntry Ended()
        {
            var duration = Stopwatch.GetElapsedTime(start);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
            return started with
            {
                Time = DateTimeOffset.Now,
                DurationMs = Math.Round(duration.TotalMilliseconds, digits: 1),
                AllocatedKB = allocated / BytesPerKilobyte,
                Branch = CheckedOutBranch.Read(repo),
            };
        }
    }
}
