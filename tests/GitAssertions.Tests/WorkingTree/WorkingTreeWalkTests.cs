using CsCheck;

using GitAssertions.Tests.Infrastructure;
using GitAssertions.WorkingTree;

using LibGit2Sharp;

namespace GitAssertions.Tests.WorkingTree;

/// <summary>
/// Compares <see cref="WorkingTreeWalk"/>, which lists the files on disk that no ignore rule hides, with a slower walk
/// that takes no shortcut. libgit2, which reads the rules for both, drops some of the <c>!</c> rules that take a file
/// back. So the walk asks libgit2 again, with the dropped rules, but only about the ignored files whose name is in such a
/// rule. If it left out one that a rule takes back, NoUntrackedFiles would not report that file.
/// </summary>
/// <remarks>
/// Git is not asked here, only used to write the repository. So the test can try far more rules in the same time than
/// <see cref="RandomIgnoreRulesTests"/>, where git is the judge. But it does not see an error that both walks make.
/// </remarks>
[Trait("Category", TestCategories.Integration)]
public sealed class WorkingTreeWalkTests
{
    /// <summary>
    /// How long the test looks for a set of rules that fails, and then for a smaller one. It is a time and not a number
    /// of sets, so that a slow machine tries fewer sets and does not run into the timeout.
    /// </summary>
    private const int SearchSeconds = 4;

    // Trigger: A repository's .gitignore files hold any rules, such as one that ignores a path and a later "!" rule that
    //          takes it back.
    // Behavior: The walk finds the files that it finds when no rule was dropped in the first place.
    // Assertion: The two lists of files are the same for every set of rules tried in four seconds. A failure prints the
    //            smallest set found for which they differ, and both lists.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task FindVisible_AnyIgnoreRules_FindsTheFilesOfTheWalkWithoutShortcut()
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();
        await IgnoreRulesTree.WriteToAsync(repo);
        using var repository = new Repository(repo.Root);
        var trackedPaths = new RepositoryContents(repository, repo.Root).TrackedPaths;

        // Assert
        IgnoreRuleSetGenerator.Correct.Sample(
            rules =>
            {
                rules.WriteTo(repo);
                var ignoreRules = DroppedIgnoreRules.Read(repository, trackedPaths);
                WorkingTreeWalk.FindVisible(repository, repo.Root, ignoreRules)
                    .ShouldBe(FindVisibleWithoutShortcut(repo.Root, ignoreRules));
            },
            time: SearchSeconds,
            threads: 1); // the sets are written into one repository, one after the other
    }

    /// <summary>The files no rule hides, from one walk that starts with the dropped rules given back.</summary>
    private static GitPath[] FindVisibleWithoutShortcut(string repoPath, DroppedIgnoreRules ignoreRules)
    {
        // With an index that does not exist, every file is untracked, so the walk lists the tracked files too.
        var options = new RepositoryOptions { IndexPath = Path.Combine(repoPath, ".git", "no-such-index") };
        using var withoutIndex = new Repository(repoPath, options);
        ignoreRules.GiveBack(withoutIndex);
        return WorkingTreeWalk.FindUntracked(withoutIndex);
    }
}
