namespace GitAssertions.Tests;

/// <summary>
/// Pins how <see cref="GitPath"/>, a path from the root of the repository, finds the folders of a file. The checks use
/// it to ask about each folder above a file, such as whether an ignore rule matches it.
/// </summary>
public sealed class GitPathTests
{
    // Trigger: A check asks which folders a path is in, for a file, for a folder and for a file in the root.
    // Behavior: It gets the path of every folder on the way down, from the root of the repository, the topmost first. A
    //           folder counts itself, as the last one.
    // Assertion: The folders in each row, each with a slash at the end.
    [Theory]
    [InlineData("bin/Debug/app.dll", new[] { "bin/", "bin/Debug/" })]
    [InlineData("bin/Debug/", new[] { "bin/", "bin/Debug/" })]
    [InlineData("readme.txt", new string[0])]
    public void FolderPaths_OfAnyPath_ListsThemFromTheTop(string path, string[] folders)
    {
        // Act
        var result = new GitPath(path).FolderPaths();

        // Assert
        result.Select(static folder => folder.ToString()).ShouldBe(folders);
    }

    // Trigger: A check asks for the folder that holds a file or a folder.
    // Behavior: It gets the folder one level up. For a folder that is not the folder itself, and in the root it is the
    //           root, which is empty.
    // Assertion: The parent in each row.
    [Theory]
    [InlineData("src/lib/a.cs", "src/lib/")]
    [InlineData("src/lib/", "src/")]
    [InlineData("src/", "")]
    [InlineData("readme.txt", "")]
    public void Parent_OfAFileOrAFolder_IsTheFolderThatHoldsIt(string path, string parent)
    {
        // Act
        var result = new GitPath(path).Parent;

        // Assert
        result.Value.ShouldBe(parent);
    }
}
