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

    /// <summary>
    /// The one test of <see cref="PerformanceManualTests"/> whose checks take minutes, on a copied repository of 100,000
    /// files. It has a category of its own, so that a run of <see cref="Performance"/> stays short:
    /// <c>dotnet test -- --explicit only --filter-trait "Category=PerformanceExtreme"</c>.
    /// </summary>
    public const string PerformanceExtreme = "PerformanceExtreme";

    /// <summary>
    /// The test that downloads popular public repositories and compares the checks with git on them
    /// (<see cref="RealRepositoriesManualTests"/>). It is explicit too: README (Build) says how to run it.
    /// </summary>
    public const string RealRepositories = "RealRepositories";
}
