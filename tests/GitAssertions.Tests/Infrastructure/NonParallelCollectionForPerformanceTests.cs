namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// An xUnit test collection definition: <see cref="PerformanceManualTests"/> joins it to run on its own, never at the same
/// time as any other test, because a time taken while other tests run measures them too. It holds no code; the
/// attribute below is all it is, and <see cref="NonParallelCollectionForCurrentDirectoryTests"/> says how it works.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class NonParallelCollectionForPerformanceTests
{
    /// <summary>The collection's name, which is also how a test runner displays it.</summary>
    public const string Name = "Tests that measure time (run alone)";
}
