using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests.Checks;

/// <summary>
/// Pins the MustBeIgnored check: it fails for every path of <see cref="RunAllOptions.MustBeIgnored"/> that Git does not
/// ignore, however that came about.
/// </summary>
/// <remarks>
/// The check has no method of its own, so <see cref="BothWays"/> does not apply. The tests run
/// <see cref="GitAssert.RunAll(RunAllOptions)"/> with the option and pin the result of this one check, or the whole
/// result where its place among the others matters.
/// </remarks>
public sealed class MustBeIgnoredTests
{
    private const string IgnoreFile = ".gitignore";

    // Trigger: An owner lists secrets/ in the option. The rule is in place, in one of the ways a person or an agent may
    //          write it, and the folder does not exist, as on CI. In the last row one file of the folder is brought
    //          back on purpose.
    // Behavior: Git ignores a file in secrets/ whichever rule says so, so the check passes.
    // Assertion: The shared healthy snapshot of the check: healthy, no files, "MustBeIgnored: OK.".
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData("secrets/")]
    [InlineData("**/secrets/")]
    [InlineData("[Ss]ecrets/")]
    [InlineData($"secrets/*{Lf}!secrets/readme.md")]
    public async Task MustBeIgnored_FolderIgnoredByAnyRule_IsHealthy(string rules)
    {
        // Arrange
        using var repo = CreateWithRules(rules);

        // Act
        var result = Check(repo, "secrets/");

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(RunAllOptions.MustBeIgnored), result);
    }

    // Trigger: An owner lists secrets/ in the option. The rule for it is right, and the line beside it in .gitignore has
    //          a typing error at its end: a backslash, or a "!" rule with a vertical tab.
    // Behavior: The mistyped rule matches nothing in Git and changes no other rule, so the check passes. libgit2 would
    //           join the first one with the rule below it, and bring the folder back by the second.
    // Assertion: The shared healthy snapshot of the check.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData($@"logs\{Lf}secrets/")]
    [InlineData($@"  \{Lf}secrets/")]
    [InlineData($"secrets/*{Lf}!secrets/**\v")]
    public async Task MustBeIgnored_MistypedRuleBesideTheRule_IsHealthy(string rules)
    {
        // Arrange
        using var repo = CreateWithRules(rules);

        // Act
        var result = Check(repo, "secrets/");

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(RunAllOptions.MustBeIgnored), result);
    }

    // Trigger: An owner lists secrets/ in the option, and the only rule for it has a typing error at its end: a
    //          backslash, or a tab, a vertical tab or a form feed, which no editor shows.
    // Behavior: Such a rule matches nothing in Git, so the check fails. libgit2 would take it for secrets/.
    // Assertion: One snapshot for every row. It lists secrets/.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData($@"secrets\{CrLf}")]
    [InlineData(@"secrets\")]
    [InlineData($@"secrets\/{Lf}")]
    [InlineData($"secrets/\t{Lf}")]
    [InlineData($"secrets/\t {Lf}")]
    [InlineData($"secrets/\v{Lf}")]
    [InlineData($"secrets/\f{Lf}")]
    public async Task MustBeIgnored_OnlyRuleIsMistyped_FailsAndListsIt(string content)
    {
        // Arrange
        using var repo = TempRepo.Create().AddFile(IgnoreFile, content).Stage(IgnoreFile).Commit();

        // Act
        var result = Check(repo, "secrets/");

        // Assert
        await CheckResultSnapshot.VerifySameForEveryRow(result);
    }

    // Trigger: An agent removes the rule for secrets/ from .gitignore and stages the edit. The folder with key.txt in
    //          it is on disk.
    // Behavior: MustBeIgnored fails first and says to ignore the folder again, and not to add its files. Its message
    //           stands above the one of NoUntrackedFiles, which offers to add key.txt.
    // Assertion: The snapshot shows seven results with MustBeIgnored first, two failures, and the message of the spec's
    //            example, character for character.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task MustBeIgnored_RuleRemovedAndFileOnDisk_FailsBeforeTheOthersAndPrintsSpecExample()
    {
        // Arrange
        using var repo = CreateWithRules("secrets/");
        repo.AddFile("secrets/key.txt").AddFile(IgnoreFile, $"bin/{Lf}").Stage(IgnoreFile);

        // Act
        var result = RunAll(repo, "secrets/");

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: An agent removes the rule for secrets/, and then runs the offered git add and commits, so no other check
    //          has anything left to report.
    // Behavior: The check looks at the rules and not at the edit, so it goes on failing.
    // Assertion: The snapshot shows seven results, with MustBeIgnored as the only failure.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task MustBeIgnored_RuleRemovedAndFileCommitted_IsTheOnlyFailure()
    {
        // Arrange
        using var repo = CreateWithRules("secrets/");
        repo.AddFile("secrets/key.txt").AddFile(IgnoreFile, $"bin/{Lf}").Stage(IgnoreFile, "secrets/key.txt").Commit();

        // Act
        var result = RunAll(repo, "secrets/");

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: CI checks out a commit whose .gitignore has lost the rules for secrets/ and .env. Neither is in the
    //          repository, so neither is on disk.
    // Behavior: The check does not need the paths to exist. It lists both, as the option has them.
    // Assertion: The snapshot shows both paths in the files and in the message, whose first line counts two.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task MustBeIgnored_TwoRulesMissingAndNothingOnDisk_FailsAndListsBoth()
    {
        // Arrange
        using var repo = CreateWithRules("bin/");

        // Act
        var result = Check(repo, "secrets/", "bin/", ".env");

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: An agent leaves the rule for secrets/ alone and adds !secrets/ below it.
    // Behavior: The last rule that matches decides, so Git does not ignore the folder, and the check fails.
    // Assertion: The snapshot lists secrets/.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task MustBeIgnored_NegatedRuleBelow_FailsAndListsIt()
    {
        // Arrange
        using var repo = CreateWithRules($"secrets/{Lf}!secrets/");

        // Act
        var result = Check(repo, "secrets/");

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: The rule is [Ss]ecrets/, and an agent adds !/secrets/ below it. libgit2 drops such a "!" rule, so it
    //          still calls the folder ignored, and Git does not.
    // Behavior: The check answers as Git does, and fails.
    // Assertion: The snapshot lists secrets/.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task MustBeIgnored_NegatedRuleThatLibGit2Drops_FailsAndListsIt()
    {
        // Arrange
        using var repo = CreateWithRules($"[Ss]ecrets/{Lf}!/secrets/");

        // Act
        var result = Check(repo, "secrets/");

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A test skips every check that has a member in GitCheck, and lists .env, which no rule ignores.
    // Behavior: Skip does not reach MustBeIgnored: it runs because the option lists a path.
    // Assertion: The snapshot shows MustBeIgnored as the one result, failing, and the header "1 of 1 Git checks
    //            failed." above the line that names the six skipped checks.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task MustBeIgnored_EveryOtherCheckSkipped_StillRuns()
    {
        // Arrange
        using var repo = CreateWithRules("bin/");
        var options = new RunAllOptions { Skip = Enum.GetValues<GitCheck>(), MustBeIgnored = [".env"] };

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(options);

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A test author leaves an empty string in the option, for example from a setting that is missing.
    // Behavior: RunAll refuses it. Passing would look as if the path were guarded.
    // Assertion: An ArgumentException.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData("")]
    [InlineData(" ")]
    public void MustBeIgnored_BlankPath_Throws(string path)
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Assert
        Should.Throw<ArgumentException>(() => RunAll(repo, path));
    }

    /// <summary>A repository whose committed <c>.gitignore</c> holds <paramref name="rules"/>.</summary>
    private static TempRepo CreateWithRules(string rules)
    {
        return TempRepo.Create().AddFile(IgnoreFile, $"{rules}{Lf}").Stage(IgnoreFile).Commit();
    }

    private static RunAllResult RunAll(TempRepo repo, params string[] paths)
    {
        return GitAssert.Open(repo.Root).RunAll(new RunAllOptions { MustBeIgnored = paths });
    }

    /// <summary>What this check alone answers, taken from the result of RunAll.</summary>
    private static CheckResult Check(TempRepo repo, params string[] paths)
    {
        return RunAll(repo, paths).Results
            .Single(static result => result.Rule is nameof(RunAllOptions.MustBeIgnored));
    }
}
