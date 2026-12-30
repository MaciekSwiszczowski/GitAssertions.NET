using CsCheck;

using GitAssertions.Checks;
using GitAssertions.Tests.Infrastructure;
using GitAssertions.WorkingTree;

using LibGit2Sharp;

namespace GitAssertions.Tests.WorkingTree;

/// <summary>
/// Compares what the checks find in the folders of <see cref="RunAllOptions.Folders"/> with what they find in the whole
/// repository. The limited run opens only those folders, and reads only their part of the index. If it missed a rule or a
/// file on the way, a check would pass in a folder where it fails without the option.
/// </summary>
/// <remarks>
/// Git is not asked here, only used to write the repository. Other tests compare the answer for the whole repository
/// with git's, such as <see cref="IgnoreRules.RandomIgnoreRulesTests"/>.
/// <para>
/// It is explicit, as every property test is, so CI and a plain <c>dotnet test</c> never run it. README (Build) says how
/// to run it, after a change to how the checks are limited to folders.
/// </para>
/// </remarks>
[Trait("Category", TestCategories.Integration)]
public sealed class CheckedFoldersManualTests
{
    /// <summary>How long the test looks for a case that fails, as in <see cref="UntrackedFilesManualTests"/>.</summary>
    private const int SearchSeconds = 4;

    private const int MostFolders = 3;

    /// <summary>One to three folders of the tree, but not the root, which stands first in the list.</summary>
    private static readonly Gen<string[]> SomeFolders =
        Gen.OneOf(IgnoreRulesTree.Folders[1..]).Array[1, MostFolders];

    // Trigger: An owner names any folders of a repository with new, deleted and ignored files, and any .gitignore files.
    // Behavior: The checks find in these folders, and directly in those above, what they find there without the option.
    // Assertion: The files of each of the three checks are the same as that part of its files in the whole repository,
    //            for every case tried in four seconds. A failure prints the smallest case found, and both lists.
    [Fact(Explicit = true, Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task LimitedTo_AnyFoldersAndIgnoreRules_FindsThatPartOfTheWhole()
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();
        await IgnoreRulesTree.WriteToAsync(repo);

        // Assert
        // ReSharper disable AccessToDisposedClosure - Sample returns after the last call of the lambda
        Gen.Select(IgnoreRuleSetGenerator.Correct, SomeFolders).Sample(
            (rules, folders) =>
            {
                rules.WriteTo(repo);

                // A new one each time. An open one keeps the rules it has read when a .gitignore gets other rules of the
                // same length right after.
                using var repository = new Repository(repo.Root);
                var whole = new RepositoryContents(repository);
                var limited = new RepositoryContents(repository).LimitedTo(folders);

                Find(NoUntrackedFilesCheck.Run, limited)
                    .ShouldBe(PartOf(Find(NoUntrackedFilesCheck.Run, whole), folders));
                Find(NoUnstagedChangesCheck.Run, limited)
                    .ShouldBe(PartOf(Find(NoUnstagedChangesCheck.Run, whole), folders));

                // This check reports an ignored folder whole, so it can name files outside the folders too.
                PartOf(Find(NoTrackedIgnoredFilesCheck.Run, limited), folders)
                    .ShouldBe(PartOf(Find(NoTrackedIgnoredFilesCheck.Run, whole), folders));
            },
            time: SearchSeconds,
            threads: 1); // the rules are written into one repository, one set after the other
        // ReSharper restore AccessToDisposedClosure
    }

    /// <summary>
    /// The files that a check reports. Like <see cref="GitAssert.RunAll()"/>, it then removes the ignore rules that the
    /// check added in memory, or the next check would still go by them.
    /// </summary>
    private static IReadOnlyList<string> Find(Func<RepositoryContents, CheckResult> check, RepositoryContents contents)
    {
        var files = check(contents).Files;
        contents.Repository.Ignore.ResetAllTemporaryRules();
        return files;
    }

    private static IEnumerable<string> PartOf(IEnumerable<string> files, string[] folders)
    {
        return files.Where(path => IsChecked(path, folders));
    }

    /// <summary>
    /// Whether a file is in a named folder, or directly in one above. Written with the text of the paths only, and so
    /// not as the library does it.
    /// </summary>
    private static bool IsChecked(string path, string[] folders)
    {
        var folderOfFile = path[..(path.LastIndexOf('/') + 1)];
        return folders.Any(folder =>
            path.StartsWith(folder, StringComparison.Ordinal)
            || folder.StartsWith(folderOfFile, StringComparison.Ordinal));
    }
}
