using GitAssertions.WorkingTree;

namespace GitAssertions.Tests.WorkingTree;

/// <summary>
/// Pins when <see cref="TrackedNames.HaveClash"/> finds tracked names that differ only in letter case. The check
/// NoNameClashes asks it first, and passes at once on a no, so a clash that it overlooks is never reported.
/// <see cref="TrackedNamesManualTests"/> compares it with the thorough search on random names.
/// </summary>
public sealed class TrackedNamesTests
{
    // Trigger: A repository tracks files whose names, or the names of whose folders, differ only in letter case.
    // Behavior: That is a clash, at any depth, also between a file and a folder, and after names that do not clash.
    // Assertion: The answer is yes in every row.
    [Theory]
    [InlineData("Notes.txt", "notes.txt")]
    [InlineData("src/a.txt", "src/b.txt", "Src/c.txt")]
    [InlineData("src/lib/a.txt", "src/Lib/b.txt")]
    [InlineData("Src/lib/a.txt", "src/lib/b.txt")]
    [InlineData("notes", "Notes/a.txt")]
    public void HaveClash_NamesDifferOnlyInLetterCase_IsTrue(params string[] trackedPaths)
    {
        // Act
        var haveClash = TrackedNames.HaveClash([.. trackedPaths.Select(static path => new GitPath(path))]);

        // Assert
        haveClash.ShouldBeTrue();
    }

    // Trigger: A repository tracks files that share folders, or that have one name in different folders, or a file that
    //          is in the index more than once because of a conflict.
    // Behavior: A name that comes again in the same letter case is no clash, and neither is one in another folder.
    // Assertion: The answer is no in every row.
    [Theory]
    [InlineData("src/a.txt", "src/b.txt", "src/lib/c.txt")]
    [InlineData("src/Notes.txt", "lib/notes.txt")]
    [InlineData("a.txt", "a.txt")]
    public void HaveClash_NoNameInTwoLetterCases_IsFalse(params string[] trackedPaths)
    {
        // Act
        var haveClash = TrackedNames.HaveClash([.. trackedPaths.Select(static path => new GitPath(path))]);

        // Assert
        haveClash.ShouldBeFalse();
    }
}
