using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests;

/// <summary>
/// Pins that the checks leave no file behind in the repository they read. They open it a second time with an index file
/// that does not exist, and that file must never come into being.
/// </summary>
/// <remarks>
/// A value test, not a snapshot: it runs the checks only to drive the library, and asserts nothing about their results,
/// which the check tests pin. It compares the names of the files only, not what is in them.
/// </remarks>
public sealed class ReadOnlyTests
{
    // Trigger: A test author runs every check on a repository with an untracked file, an unstaged edit, a staged file
    //          and an ignored one.
    // Behavior: The checks only read, so .git holds the files it held before: no new index, no lock, nothing gone.
    // Assertion: The list of files under .git is the same before and after RunAll.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_RepositoryWithChanges_LeavesTheSameFilesInGitFolder()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddGitIgnore("*.log").Stage(".gitignore").Commit("Ignore logs");
        repo.AddFile("staged.txt").Stage("staged.txt");
        repo.AddFile("untracked.txt").AddFile("ignored.log").AddFile(TempRepo.InitialFile, $"changed{Lf}");
        var before = FilesInGitFolder(repo);

        // Act
        GitAssert.Open(repo.Root).RunAll();

        // Assert
        FilesInGitFolder(repo).ShouldBe(before);
    }

    private static string[] FilesInGitFolder(TempRepo repo)
    {
        return
        [
            .. Directory.EnumerateFiles(Path.Combine(repo.Root, ".git"), "*", SearchOption.AllDirectories)
                .Order(StringComparer.Ordinal),
        ];
    }
}
