namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// What the rows of <see cref="RealRepositoriesManualTests"/> share: the settings of the person who started them, and
/// one report. Both are read on first use, because xUnit creates the fixture also when no test of the class runs.
/// </summary>
public sealed class RealRepositoriesFixture
{
    private readonly Lazy<RealRepositoriesSettings> _settings = new(RealRepositoriesSettings.Read);

    private readonly Lazy<RealRepositoriesReport> _report;

    public RealRepositoriesFixture()
    {
        _report = new Lazy<RealRepositoriesReport>(() => new RealRepositoriesReport(Settings.Folder));
    }

    internal RealRepositoriesSettings Settings => _settings.Value;

    internal RealRepositoriesReport Report => _report.Value;
}
