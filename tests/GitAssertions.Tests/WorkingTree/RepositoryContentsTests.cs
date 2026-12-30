using GitAssertions.Tests.Infrastructure;
using GitAssertions.WorkingTree;

namespace GitAssertions.Tests.WorkingTree;

/// <summary>
/// Pins that <see cref="RepositoryContents"/>, which all checks of one <see cref="GitAssert.RunAll()"/> read, keeps the
/// walk over the working tree. No result of a check can show it: a second walk finds the same files, and only takes
/// longer.
/// </summary>
public sealed class RepositoryContentsTests
{
    // Trigger: RunAll checks a large repository, where one walk over the working tree takes most of the time, and two
    //          checks need the walk.
    // Behavior: Both get the same one, so libgit2 goes through the files once.
    // Assertion: The second question returns the object that the first one did.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void Walk_AskedForTwice_IsTheSameWalk()
    {
        // Arrange
        using var repo = TempRepo.Create();
        var contents = new RepositoryContents(repo.Repo);
        var first = contents.Walk;

        // Act
        var second = contents.Walk;

        // Assert
        second.ShouldBeSameAs(first);
    }
}
