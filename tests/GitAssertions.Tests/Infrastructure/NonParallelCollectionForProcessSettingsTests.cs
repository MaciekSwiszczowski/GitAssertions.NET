namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// An xUnit test collection for tests that change an environment variable, or a setting that libgit2 has for the whole
/// process. They run alone, because every other test running at that moment would read the changed setting too. The
/// attribute below is all it is, and <see cref="NonParallelCollectionForCurrentDirectoryTests"/> says how it works. A
/// test class that joins it puts the settings back in its <c>Dispose</c>.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class NonParallelCollectionForProcessSettingsTests
{
    /// <summary>The collection's name, which is also how a test runner displays it.</summary>
    public const string Name = "Tests that change settings of the process (run alone)";
}
