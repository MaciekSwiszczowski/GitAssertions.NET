using System.Globalization;

using Serilog;
using Serilog.Core;
using Serilog.Debugging;

namespace GitAssertions.Logging;

/// <summary>
/// The log file that <see cref="LoggedGitAssert"/> writes to: where it is, how long it is kept, and how several test
/// processes write to it at once. Serilog, a logging library, does the work. What an entry holds is in
/// <see cref="RunLogEntry"/>.
/// </summary>
/// <remarks>
/// Each run opens the log and closes it again, so no file handle outlives the call. A log that cannot be written throws
/// nothing: the entry is lost, and the run goes on. Whoever looks for the reason turns on <see cref="SelfLog"/>, where
/// Serilog reports its own errors.
/// </remarks>
internal sealed class RunLog : IDisposable
{
    /// <summary>Two months, whichever two they are: July and August have 62 days together.</summary>
    private const int DaysKept = 62;

    private readonly Logger _logger;

    public RunLog(string folder)
    {
        _logger = new LoggerConfiguration()
            .WriteTo.File(
                Path.Combine(folder, "runs-.log"),   // Serilog puts the date before the dot
                outputTemplate: "{Message:l}{NewLine}",
                formatProvider: CultureInfo.InvariantCulture,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: null,   // 31 files by default, which would win over the days below
                retainedFileTimeLimit: TimeSpan.FromDays(DaysKept),
                shared: true)
            .CreateLogger();
    }

    /// <summary>
    /// The folder of the log on this machine. <see cref="Environment.SpecialFolderOption.DoNotVerify"/> gives the path
    /// also when local app data does not exist yet, as on a new Linux user. Without it the path would be empty there,
    /// and the log would land in the current folder, which can be the repository under test.
    /// </summary>
    public static string DefaultFolder { get; } = Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify),
        "GitAssertions");

    /// <summary>Writes the entry. It is in the file when the call returns.</summary>
    public void Write(RunLogEntry entry)
    {
        _logger.Information("{Entry:l}", entry.ToJson());
    }

    /// <summary>
    /// Closes the file. Serilog catches what goes wrong in a write, but not here, and closing writes once more what a
    /// full disk refused before. Without the catch, that would throw into a test whose run was fine.
    /// </summary>
    public void Dispose()
    {
        try
        {
            _logger.Dispose();
        }
        catch (Exception exception)
        {
            SelfLog.WriteLine("The run log of GitAssertions could not be closed: {0}", exception);
        }
    }
}
