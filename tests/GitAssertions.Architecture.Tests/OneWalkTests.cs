using System.Reflection;

using GitAssertions.Tests;

namespace GitAssertions.Architecture.Tests;

/// <summary>
/// Fails when a second class of the library asks libgit2 for a status. Each status walks through the whole working tree,
/// which is most of the time that <c>RunAll</c> takes in a large repository. So one class does it, once, and every check
/// takes its part of the answer from there (<c>src/GitAssertions/WorkingTree/WorkingTreeWalk.cs</c>).
/// </summary>
public sealed class OneWalkTests
{
    private static readonly string LibraryFolder = Path.Combine(
        typeof(OneWalkTests).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(static attribute => string.Equals(attribute.Key, "RepositoryRoot", StringComparison.Ordinal))
            .Value!,
        "src",
        "GitAssertions");

    // Trigger: Someone adds a check, or changes one, and calls RetrieveStatus or RetrieveStatus's one-file form in it.
    // Behavior: The library's source has one class that calls it.
    // Assertion: The only file with the name of that method in it is WorkingTreeWalk.cs, and it is there once.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task Library_AsksForAStatus_InOnePlaceOnly()
    {
        // Act
        List<string> calls = [];
        foreach (var file in Directory.EnumerateFiles(LibraryFolder, "*.cs", SearchOption.AllDirectories))
        {
            var text = await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken);
            calls.AddRange(Enumerable.Repeat(Path.GetFileName(file), text.AsSpan().Count("RetrieveStatus(")));
        }

        // Assert
        calls.ShouldBe(["WorkingTreeWalk.cs"]);
    }
}
