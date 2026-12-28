namespace GitAssertions.Tests;

/// <summary>
/// The names tests are tagged with, so a run can pick them by trait, for example
/// <c>dotnet test -- --filter-trait "Category=Integration"</c>.
/// </summary>
internal static class TestCategories
{
    /// <summary>
    /// A test that runs the real git CLI. It is tagged, never skipped: a machine without a usable git fails these
    /// tests, so they cannot drop out of a run unnoticed.
    /// </summary>
    public const string Integration = "Integration";

    /// <summary>
    /// A test that measures how long the checks take on a large repository (<see cref="PerformanceManualTests"/>). It is
    /// explicit too, so it runs only when asked for:
    /// <c>dotnet test -- --explicit only --filter-trait "Category=Performance"</c>.
    /// </summary>
    public const string Performance = "Performance";
}
