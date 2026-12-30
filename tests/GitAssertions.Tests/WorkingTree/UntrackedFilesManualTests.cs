using CsCheck;

using GitAssertions.IgnoreRules;
using GitAssertions.Tests.Infrastructure;
using GitAssertions.WorkingTree;

using LibGit2Sharp;

namespace GitAssertions.Tests.WorkingTree;

/// <summary>
/// Compares the files that <see cref="UntrackedFiles"/> finds with those of a slower way that takes no shortcut.
/// libgit2, which reads the rules for both, drops some of the <c>!</c> rules that take a file back. So the class asks
/// libgit2 again, with the dropped rules, but only about the ignored files that have a name of such a rule in their
/// path. If it left out one that a rule takes back, NoUntrackedFiles would not report that file.
/// </summary>
/// <remarks>
/// Git is not asked here, only used to write the repository. So the test can try far more rules in the same time than
/// <see cref="IgnoreRules.RandomIgnoreRulesTests"/>, where git is the judge. But it does not see an error that both ways make.
/// <para>
/// It is explicit, as every property test is, so CI and a plain <c>dotnet test</c> never run it. README (Build) says how
/// to run it, after a change to how the checks find untracked files.
/// </para>
/// </remarks>
[Trait("Category", TestCategories.Integration)]
public sealed class UntrackedFilesManualTests
{
    /// <summary>
    /// How long the test looks for a set of rules that fails, and then for a smaller one. It is a time and not a number
    /// of sets, so that a slow machine tries fewer sets and does not run into the timeout.
    /// </summary>
    private const int SearchSeconds = 4;

    // Trigger: A repository's .gitignore files hold any rules, such as one that ignores a path and a later "!" rule that
    //          takes it back.
    // Behavior: The files are those that libgit2 finds when no rule was dropped in the first place.
    // Assertion: The two lists of files are the same for every set of rules tried in four seconds. A failure prints the
    //            smallest set found for which they differ, and both lists.
    [Fact(Explicit = true, Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task Find_AnyIgnoreRules_FindsTheFilesOfTheWayWithoutShortcut()
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();
        await IgnoreRulesTree.WriteToAsync(repo);
        var trackedPaths = TrackedPathsOf(repo);

        // Assert
        // ReSharper disable AccessToDisposedClosure - Sample returns after the last call of the lambda
        IgnoreRuleSetGenerator.Correct.Sample(
            rules =>
            {
                rules.WriteTo(repo);

                // A new one each time. An open one keeps the rules it has read when a .gitignore gets other rules of the
                // same length right after.
                using var repository = new Repository(repo.Root);
                var ignoreRules = DroppedIgnoreRules.Read(new IgnoreFiles(repo.Root), trackedPaths);
                var walk = WorkingTreeWalk.Run(repository, onlyIn: []);
                UntrackedFiles.Find(repository, walk, trackedPaths, ignoreRules, CheckedFolders.Everything).Files
                    .ShouldBe(FindUntrackedWithoutShortcut(repo.Root, ignoreRules, trackedPaths), ignoreOrder: true);
            },
            time: SearchSeconds,
            threads: 1); // the sets are written into one repository, one after the other
        // ReSharper restore AccessToDisposedClosure
    }

    private static IReadOnlyList<GitPath> TrackedPathsOf(TempRepo repo)
    {
        using var repository = new Repository(repo.Root);
        return new RepositoryContents(repository).TrackedPaths;
    }

    /// <summary>
    /// The files on disk that no rule hides, with the dropped rules given back from the start, less the tracked ones.
    /// </summary>
    private static IEnumerable<GitPath> FindUntrackedWithoutShortcut(
        string repoPath,
        DroppedIgnoreRules ignoreRules,
        IEnumerable<GitPath> trackedPaths)
    {
        // With an index that does not exist, every file is untracked to libgit2. So it never walks into an ignored
        // folder, which it does for a tracked file.
        var options = new RepositoryOptions { IndexPath = Path.Combine(repoPath, ".git", "no-such-index") };
        using var withoutIndex = new Repository(repoPath, options);
        ignoreRules.GiveBack(withoutIndex);
        var status = withoutIndex.RetrieveStatus(new StatusOptions
        {
            Show = StatusShowOption.WorkDirOnly,
            RecurseUntrackedDirs = true,
        });
        return status.Untracked.Select(static entry => new GitPath(entry.FilePath)).Except(trackedPaths);
    }
}
