using GitAssertions.IgnoreRules;
using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests.IgnoreRules;

/// <summary>
/// Pins what <see cref="IgnoreFiles"/>, which reads the rules of a <c>.gitignore</c> for the checks, does with a file
/// that it cannot read. The rules themselves are pinned by <see cref="IgnoreRuleTests"/>.
/// </summary>
public sealed class IgnoreFilesTests
{
    // Trigger: A test runs the checks at the moment in which another program writes the .gitignore and holds it open.
    // Behavior: The file counts as one without rules, and the checks go on.
    // Assertion: The list of rules is empty, and nothing is thrown.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RulesIn_FileHeldByAnotherProgram_IsEmpty()
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();
        repo.AddGitIgnore("*.log");

        // FileShare.None keeps every other reader out, on Linux and macOS too, as long as it is a .NET program:
        // https://learn.microsoft.com/dotnet/api/system.io.fileshare
        using var writer = new FileStream(
            Path.Combine(repo.Root, ".gitignore"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        // Act
        var rules = new IgnoreFiles(repo.Root).RulesIn(".gitignore");

        // Assert
        rules.ShouldBeEmpty();
    }
}
