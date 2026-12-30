using CsCheck;

using GitAssertions.IgnoreRules;
using GitAssertions.Tests.Infrastructure;
using GitAssertions.WorkingTree;

using LibGit2Sharp;

namespace GitAssertions.Tests.IgnoreRules;

/// <summary>
/// Compares <see cref="PossibleIgnoreRules"/>, which tells by the names alone which tracked files no ignore rule can
/// match, with asking libgit2 about every file. The check NoTrackedIgnoredFiles never looks at the files of a no again,
/// so a wrong no would hide an ignored file. <see cref="PossibleIgnoreRulesTests"/> has the rules that are known to be
/// difficult, and this test looks for others.
/// </summary>
/// <remarks>
/// It is explicit, as every property test is, so CI and a plain <c>dotnet test</c> never run it. README (Build) says how
/// to run it, after a change to how the checks read ignore rules.
/// </remarks>
[Trait("Category", TestCategories.Integration)]
public sealed class PossibleIgnoreRulesManualTests
{
    /// <summary>How long the test looks for rules that fail, as in <see cref="WorkingTree.UntrackedFilesManualTests"/>.</summary>
    private const int SearchSeconds = 4;

    // Trigger: A repository's .gitignore files hold any rules, with wildcards, "!" rules, and one file below another.
    // Behavior: A file that libgit2 takes for ignored, with the "!" rules it drops given back, is one that a rule may
    //           ignore.
    // Assertion: No file is missed for any set of rules tried in four seconds. A failure prints the smallest set found,
    //            and the files.
    [Fact(Explicit = true, Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task MayIgnore_AnyIgnoreRules_IsTrueForEveryIgnoredFile()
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
                var files = new IgnoreFiles(repo.Root);
                var possibleRules = PossibleIgnoreRules.Read(repository, files, trackedPaths);
                DroppedIgnoreRules.Read(files, trackedPaths).GiveBack(repository);
                var ignoredFolders = new IgnoredFolders(repository);
                trackedPaths.Where(path => ignoredFolders.IsIgnored(path) && !possibleRules.MayIgnore(path))
                    .ShouldBeEmpty();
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
}
