using System.Globalization;

namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// The file that <see cref="RealRepositoriesManualTests"/> writes for the person who started it:
/// <c>reports/&lt;date&gt;-&lt;time&gt;.txt</c> beside the clones, one for each test run. The log of
/// <c>GitAssertions.Logging</c> has what the library said, and this file what the log does not know: the seed, the
/// changes that were made, and git's answer where it differs.
/// </summary>
internal sealed class RealRepositoriesReport
{
    private readonly string _file;

    public RealRepositoriesReport(string folder)
    {
        var reports = Directory.CreateDirectory(Path.Combine(folder, "reports"));
        var start = TimeProvider.System.GetLocalNow().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        _file = Path.Combine(reports.FullName, $"{start}.txt");
    }

    /// <summary>
    /// Adds a line. It is on disk when this returns, so the last line of a run that took the process down says where that
    /// was.
    /// </summary>
    public void Write(string line)
    {
        File.AppendAllText(_file, $"{line}{Environment.NewLine}");
    }
}
