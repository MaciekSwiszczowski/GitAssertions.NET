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

    // Trigger: A developer of the library compares a path with one that may be missing. IEqualityComparer allows a null.
    // Behavior: A missing path is no file, so it is the same only as another missing one. Nothing is thrown.
    // Assertion: No for a path and a null, whichever comes first, and yes for two nulls.
    [Theory]
    [InlineData("README.md", null, false)]
    [InlineData(null, "README.md", false)]
    [InlineData(null, null, true)]
    public void Equals_PathIsNull_IsTheSameOnlyAsAnotherNull(string? name, string? otherName, bool areSame)
    {
        // Arrange
        var path = name is null ? null : new GitPath(name);
        var otherPath = otherName is null ? null : new GitPath(otherName);

        // Act
        var result = GitPathComparer.ByCase.Equals(path, otherPath);

        // Assert
        result.ShouldBe(areSame);
    }

    // Trigger: A repository holds a submodule in lib/, and a check asks which paths belong to it.
    // Behavior: Every path below the folder does, and the folder itself. Letter case counts only where Git says so.
    // Assertion: The answer in each row; no for a name that only starts like the folder, and for a folder above it.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData("lib/src/a.c", false, true)]
    [InlineData("lib/", false, true)]
    [InlineData("library/a.c", false, false)]
    [InlineData("li", false, false)]
    [InlineData("Lib/a.c", false, false)]
    [InlineData("Lib/a.c", true, true)]
    public void IsIn_Folder_TakesWhatIsBelowIt(string path, bool ignoresCase, bool isInFolder)
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.Repo.Config.Set("core.ignorecase", ignoresCase);

        // Act
        var result = GitPathComparer.For(repo.Repo).IsIn(new GitPath(path), new GitPath("lib/"));

        // Assert
        result.ShouldBe(isInFolder);
    }
}
