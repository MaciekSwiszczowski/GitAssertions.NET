using CsCheck;

using GitAssertions.IgnoreRules;
using GitAssertions.Tests.Infrastructure;
using GitAssertions.WorkingTree;

using LibGit2Sharp;

namespace GitAssertions.Tests.IgnoreRules;

/// <summary>
/// Tests <see cref="PossibleIgnoreRules"/>, which tells NoTrackedIgnoredFiles by the names alone which tracked files no
/// ignore rule can match. The check never looks at those files again. So the class may say too often that a rule may
/// match, which only costs time, but a wrong no would hide an ignored file.
/// </summary>
[Trait("Category", TestCategories.Integration)]
public sealed class PossibleIgnoreRulesTests
{
    /// <summary>How long the test looks for rules that fail, as in <see cref="WorkingTree.UntrackedFilesTests"/>.</summary>
    private const int SearchSeconds = 4;

    // Trigger: A repository's .gitignore files hold any rules, with wildcards, "!" rules, and one file below another.
    // Behavior: A file that libgit2 takes for ignored, with the "!" rules it drops given back, is one that a rule may
    //           ignore.
    // Assertion: No file is missed for any set of rules tried in four seconds. A failure prints the smallest set found,
    //            and the files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task MayIgnore_AnyIgnoreRules_IsTrueForEveryIgnoredFile()
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();
        await IgnoreRulesTree.WriteToAsync(repo);
        using var repository = new Repository(repo.Root);
        var trackedPaths = new RepositoryContents(repository).TrackedPaths;

        // Assert
        IgnoreRuleSetGenerator.Correct.Sample(
            rules =>
            {
                rules.WriteTo(repo);
                var files = new IgnoreFiles(repo.Root);
                var possibleRules = PossibleIgnoreRules.Read(repository, files, trackedPaths);
                repository.Ignore.ResetAllTemporaryRules();
                DroppedIgnoreRules.Read(files, trackedPaths).GiveBack(repository);
                var ignoredFolders = new IgnoredFolders(repository);
                trackedPaths.Where(path => ignoredFolders.IsIgnored(path) && !possibleRules.MayIgnore(path))
                    .ShouldBeEmpty();
            },
            time: SearchSeconds,
            threads: 1); // the sets are written into one repository, one after the other
    }

    // Trigger: The root .gitignore holds one rule, written in a way that few people use, and Git ignores the path by it.
    // Behavior: The rule may ignore the path, also where the class does not know what each character of it means.
    // Assertion: The answer is yes in every row, as that of "git check-ignore --no-index" is.
    // https://git-scm.com/docs/gitignore#_pattern_format
    [Theory]
    [InlineData("caf??.txt", "café.txt")] // Git counts bytes, and é has two
    [InlineData("caf[!a][!a].txt", "café.txt")]
    [InlineData("[[:alpha:]]at.txt", "cat.txt")]
    [InlineData("[]x]at.txt", "]at.txt")]
    [InlineData(@"[\]x]at.txt", "]at.txt")]
    [InlineData("[a-c]at.txt", "bat.txt")]
    [InlineData("[^a-c]at.txt", "rat.txt")]
    [InlineData("a[!/]c/d.txt", "abc/d.txt")] // a slash in a bracket does not separate two names
    [InlineData("a/***/d.txt", "a/b/c/d.txt")]
    [InlineData("a/**/d.txt", "a/d.txt")]
    [InlineData("a/**", "a/b/c.txt")]
    [InlineData("**/b/c.txt", "a/b/c.txt")]
    [InlineData("/a/b**d/", "a/bcd/e.txt")]
    [InlineData(@"\!a.txt", "!a.txt")]
    [InlineData(@"\#a.txt", "#a.txt")]
    [InlineData(@"a\/b.txt", "a/b.txt")]
    [InlineData(@"a.txt\ ", "a.txt ")]
    [InlineData("a.txt  ", "a.txt")]
    [InlineData("/lib/", "lib/")] // a submodule, which is a folder to Git
    public void MayIgnore_RuleWrittenInAnUnusualWay_IsTrue(string rule, string path)
    {
        // Act
        var mayIgnore = MayIgnore([rule], path);

        // Assert
        mayIgnore.ShouldBeTrue();
    }

    // Trigger: Where Git ignores case, as on Windows, a "!" rule should bring BIN/ back. But its capital letter is after
    //          a backslash or alone in a bracket, and so it matches nothing.
    // Behavior: Such a rule does not count as one that brings the file back, because Git still ignores it.
    // Assertion: The answer is yes in every row. "git -c core.ignorecase=true check-ignore --no-index" says so too.
    [Theory]
    [InlineData(@"!\BIN")]
    [InlineData(@"!B\IN")]
    [InlineData("![B]IN")]
    public void MayIgnore_NegatedRuleWithACapitalThatGitDoesNotMatch_IsTrue(string negatedRule)
    {
        // Act
        var mayIgnore = MayIgnore(["BIN", negatedRule], "BIN/a.txt");

        // Assert
        mayIgnore.ShouldBeTrue();
    }

    // Trigger: The root .gitignore holds rules that look like the path, or that ignore it and then take it back.
    // Behavior: No rule can ignore the path, so the check does not have to ask libgit2, which takes far longer.
    // Assertion: The answer is no in every row.
    [Theory]
    [InlineData("a.txt.bak", "*.txt")]
    [InlineData("src/a.txt", "/a.txt")]
    [InlineData("src/a.txt", "lib/**/a.txt")]
    [InlineData("a/b/c.txt", "a/c.txt")]
    [InlineData("bin", "bin/")] // a file, and the rule is for folders
    [InlineData("binary/a.txt", "[Bb]in/")]
    [InlineData("src/a.cs", "*", "!*/", "!*.cs")]
    [InlineData("tools/bin/a.txt", "bin/", "!/tools/bin/")]
    [InlineData("tools/Bin/a.txt", "[Bb]in/", "!/tools/[Bb]in/")]
    [InlineData("a/b/c/d.txt", "*.txt", "!a/**")]
    public void MayIgnore_RulesThatDoNotIgnoreThePath_IsFalse(string path, params string[] rules)
    {
        // Act
        var mayIgnore = MayIgnore(rules, path);

        // Assert
        mayIgnore.ShouldBeFalse();
    }

    /// <summary>Asks about <paramref name="path"/> in a repository with these rules in its root.</summary>
    private static bool MayIgnore(string[] rules, string path)
    {
        using var repo = TempRepo.CreateUnborn();
        repo.AddFile(".gitignore", string.Join(Lf, rules));
        using var repository = new Repository(repo.Root);
        return PossibleIgnoreRules.Read(repository, new IgnoreFiles(repo.Root), [new GitPath(".gitignore")])
            .MayIgnore(new GitPath(path));
    }
}
