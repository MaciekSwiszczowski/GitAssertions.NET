using GitAssertions.Tests.Infrastructure;
using GitAssertions.WorkingTree;

namespace GitAssertions.Tests.WorkingTree;

/// <summary>
/// Pins which names <see cref="GitPathComparer"/> takes for one file. The tests of the checks reach these cases only
/// where the file system ignores letter case, and two names of different length only when their hashes collide.
/// </summary>
public sealed class GitPathComparerTests
{
    // Trigger: A repository on Windows or macOS, where Git ignores letter case, holds two names that are nearly the same.
    // Behavior: They are one file when they differ only in the case of the letters A to Z, as in Git.
    // Assertion: One file for README.md and Readme.md, also below a folder with accented letters; two for an accented
    //            letter in another case, and for a name that only starts like the other.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData("README.md", "Readme.md", true)]
    [InlineData("été/README.md", "été/Readme.md", true)]
    [InlineData("Été.txt", "été.txt", false)]
    [InlineData("notes.txt", "notes.txt.bak", false)]
    public void Equals_RepositoryIgnoresLetterCase_IgnoresOnlyTheCaseOfAToZ(
        string name, string otherName, bool areOneFile)
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.Repo.Config.Set("core.ignorecase", true);

        // Act
        var result = GitPathComparer.For(repo.Repo).Equals(new GitPath(name), new GitPath(otherName));

        // Assert
        result.ShouldBe(areOneFile);
    }

    // Trigger: A repository whose config does not say whether letter case counts, as git init writes it on Linux.
    // Behavior: Git then tells names apart by their case.
    // Assertion: README.md and Readme.md are two files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void Equals_IgnoreCaseNotSet_TellsNamesApartByCase()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.Repo.Config.Unset("core.ignorecase");

        // Act
        var result = GitPathComparer.For(repo.Repo).Equals(new GitPath("README.md"), new GitPath("Readme.md"));

        // Assert
        result.ShouldBeFalse();
    }
}
