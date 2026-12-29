using GitAssertions.Checks;
using GitAssertions.Findings;
using GitAssertions.Fixes;
using GitAssertions.Tests.Infrastructure;

using LibGit2Sharp;

namespace GitAssertions.Tests;

/// <summary>
/// Pins <see cref="GitAssert.RunAll()"/>. It runs the six checks one after another, and a failing check does not stop
/// the ones after it. It reports every result, healthy ones included, and the failing ones again in
/// <see cref="RunAllResult.Failures"/> and in one message. <see cref="GitAssert.RunAll(RunAllOptions)"/> leaves out the
/// checks it is told to skip, and the message names them.
/// </summary>
/// <remarks>
/// The scenarios of each check are pinned by its own tests and not repeated here. Those tests also show that a check
/// answers in RunAll what it answers by itself (<see cref="BothWays"/>). The one exception is a repository with no
/// commits, which goes through every check at once.
/// <para>
/// The tests of what RunAll reports end in a snapshot (<see cref="CheckResultSnapshot"/>) and assert nothing else. The
/// healthy ones that skip no check share RunAll.IsHealthy.verified.txt. The others are value tests, because a snapshot
/// cannot show what they pin: an exception, a result that cannot be changed after it is made, that every check has its
/// own member of <see cref="GitCheck"/>, and the number of tracked files and the duration, which the snapshots leave
/// out.
/// </para>
/// </remarks>
public sealed class RunAllTests
{
    /// <summary>Every member of <see cref="GitCheck"/>, so a check added later is tested without a new row.</summary>
    public static TheoryData<GitCheck> Checks => [.. Enum.GetValues<GitCheck>()];

    // Trigger: An agent finishes its work and leaves the repository exactly as it was committed.
    // Behavior: Every check passes, so RunAll is healthy and says so in one line.
    // Assertion: The shared healthy snapshot: six healthy results in the spec's order, no failures, and the message
    //            "All Git checks passed.".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task RunAll_CleanRepository_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Act
        var result = GitAssert.Open(repo.Root).RunAll();

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.RunAll), result);
    }

    // Trigger: An agent works in a repository created with git init, before anything was committed.
    // Behavior: A repository with no commits has no HEAD commit and no index file yet, and every check passes, so
    //           RunAll is healthy and says so in one line.
    // Assertion: The shared healthy snapshot: six healthy results in the spec's order, no failures, and the message
    //            "All Git checks passed.".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task RunAll_RepositoryWithNoCommits_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();

        // Act
        var result = GitAssert.Open(repo.Root).RunAll();

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.RunAll), result);
    }

    // Trigger: An agent creates tmp/notes.txt and never adds it, and edits the tracked readme.txt and never stages it.
    // Behavior: Two checks fail and the four after them still run and pass. RunAll lists the two failures and prints
    //           the spec's RunAll example: a header, then each failing check's own message, unchanged.
    // Assertion: The snapshot shows six results, NoUntrackedFiles and NoUnstagedChanges unhealthy with their files and
    //            the other four healthy, the two failures, and the message of the spec's example, character for
    //            character.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task RunAll_UntrackedFileAndEditedFile_FailsTwoChecksAndPrintsSpecExample()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("tmp/notes.txt").AddFile(TempRepo.InitialFile, $"changed{Lf}");

        // Act
        var result = GitAssert.Open(repo.Root).RunAll();

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A team lets scratch files lie around untracked, so its test skips NoUntrackedFiles. An agent leaves
    //          tmp/notes.txt untracked, and nothing else.
    // Behavior: The check that would fail does not run, so RunAll is healthy, and its message still says what was
    //           skipped.
    // Assertion: The snapshot shows a healthy result, five results without NoUntrackedFiles, no failures, and the
    //            message "All Git checks passed." with the line "Skipped: NoUntrackedFiles." below it.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task RunAll_FailingCheckSkipped_IsHealthyAndNamesTheSkippedCheck()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("tmp/notes.txt");

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(new RunAllOptions { Skip = [GitCheck.NoUntrackedFiles] });

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A team keeps unstaged edits on purpose, so its test skips NoUnstagedChanges. An agent edits the tracked
    //          readme.txt, and creates tmp/notes.txt and never adds it.
    // Behavior: Only the untracked file is reported. The header counts the checks that ran, and the line below it names
    //           the skipped one. Nothing in the message suggests skipping another.
    // Assertion: The snapshot shows five results without NoUnstagedChanges, the one failure, and the message of the
    //            spec's example, character for character.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task RunAll_OneCheckSkippedAndAnotherFails_CountsTheChecksThatRanAndPrintsSpecExample()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("tmp/notes.txt").AddFile(TempRepo.InitialFile, $"changed{Lf}");

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(new RunAllOptions { Skip = [GitCheck.NoUnstagedChanges] });

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A test author skips every check, in an order of their own and one of them twice, in a repository with an
    //          untracked file.
    // Behavior: No check runs, so none fails and RunAll is healthy. The message does not claim that checks passed. It
    //           names each check once, in the order RunAll has.
    // Assertion: The snapshot shows a healthy result with no results and no failures, and the message "No Git checks
    //            ran." with the six checks in the spec's order below it.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task RunAll_EveryCheckSkipped_IsHealthyAndSaysThatNoCheckRan()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("tmp/notes.txt");
        var options = new RunAllOptions
        {
            Skip =
            [
                GitCheck.NoNameClashes,
                GitCheck.NoTrackedIgnoredFiles,
                GitCheck.NoConflicts,
                GitCheck.NoUntrackedFiles,
                GitCheck.NoOperationInProgress,
                GitCheck.NoConflicts,
                GitCheck.NoUnstagedChanges,
            ],
        };

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(options);

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A developer adds a check to RunAll and forgets its member in GitCheck, so nobody can skip it.
    // Behavior: Every check that RunAll runs has a member with the name of the check.
    // Assertion: The rule of each result of RunAll is the name of a member of GitCheck.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_NoOptions_RunsOnlyChecksThatHaveAnEnumMember()
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Act
        var result = GitAssert.Open(repo.Root).RunAll();

        // Assert
        result.Results.Select(static check => check.Rule).ShouldBeSubsetOf(Enum.GetNames<GitCheck>());
    }

    // Trigger: A test author skips every check but one, for each check in turn.
    // Behavior: Each member of GitCheck stands for the check of the same name, and not for another one, so skipping
    //           NoConflicts can never leave out NoOperationInProgress.
    // Assertion: The one result is that of the check that was not skipped.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [MemberData(nameof(Checks))]
    public void RunAll_EveryOtherCheckSkipped_RunsTheCheckOfThatName(GitCheck check)
    {
        // Arrange
        using var repo = TempRepo.Create();
        var options = new RunAllOptions { Skip = [.. Enum.GetValues<GitCheck>().Where(other => other != check)] };

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(options);

        // Assert
        result.Results.Select(static ran => ran.Rule).ShouldBe([check.ToString()]);
    }

    // Trigger: An agent commits src/Program.cs beside readme.txt, then creates tmp/notes.txt and never adds it.
    // Behavior: The result says how many files Git tracks, and the untracked file is not one of them.
    // Assertion: The number of tracked files is 2.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_UntrackedFileBesideTrackedOnes_CountsOnlyTheTrackedOnes()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("src/Program.cs").Stage("src/Program.cs").Commit("Add Program.cs");
        repo.AddFile("tmp/notes.txt");

        // Act
        var result = GitAssert.Open(repo.Root).RunAll();

        // Assert
        result.TrackedFileCount.ShouldBe(2);
    }

    // Trigger: A feature branch and main both change readme.txt, and merging the feature branch stops on the conflict.
    //          Nobody resolves it. The repository also tracks src/Program.cs, which has no conflict.
    // Behavior: Git keeps three versions of the conflicted file in the index, and it still counts as one file.
    // Assertion: The number of tracked files is 2.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_ConflictedFile_CountsItOnce()
    {
        // Arrange
        const string feature = "feature";
        using var repo = TempRepo.Create();
        repo.AddFile("src/Program.cs").Stage("src/Program.cs").Commit("Add Program.cs");
        repo.Diverge(
            feature,
            onFeature: static branch => branch.AddFile(TempRepo.InitialFile, $"feature{Lf}").Stage(TempRepo.InitialFile),
            onMain: static branch => branch.AddFile(TempRepo.InitialFile, $"main{Lf}").Stage(TempRepo.InitialFile));
        repo.Merge(feature);

        // Act
        var result = GitAssert.Open(repo.Root).RunAll();

        // Assert
        result.TrackedFileCount.ShouldBe(2);
    }

    // Trigger: An agent works in a repository created with git init, before anything was added or committed.
    // Behavior: There is no index file yet, so Git tracks nothing, and RunAll says so instead of failing.
    // Assertion: The number of tracked files is 0.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_RepositoryWithNoCommits_CountsNoTrackedFile()
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();

        // Act
        var result = GitAssert.Open(repo.Root).RunAll();

        // Assert
        result.TrackedFileCount.ShouldBe(0);
    }

    // Trigger: A test author skips every check, in a repository with one committed file.
    // Behavior: The number is about the repository, not about the checks, so it is there although no check ran.
    // Assertion: The number of tracked files is 1.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_EveryCheckSkipped_StillCountsTheTrackedFiles()
    {
        // Arrange
        using var repo = TempRepo.Create();
        var options = new RunAllOptions { Skip = Enum.GetValues<GitCheck>() };

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(options);

        // Assert
        result.TrackedFileCount.ShouldBe(1);
    }

    // Trigger: A test author logs how long the checks took on their repository.
    // Behavior: The result carries the time of the call.
    // Assertion: The duration is above zero.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_AnyRepository_MeasuresItsDuration()
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Act
        var result = GitAssert.Open(repo.Root).RunAll();

        // Assert
        result.Duration.ShouldBeGreaterThan(TimeSpan.Zero);
    }

    // Trigger: A test author passes null where the options belong, for example from a helper that found none.
    // Behavior: RunAll refuses the call and names the parameter, before it runs a check.
    // Assertion: An ArgumentNullException whose parameter name is "options".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_OptionsAreNull_ThrowsNamingTheParameter()
    {
        // Arrange
        using var repo = TempRepo.Create();
        var git = GitAssert.Open(repo.Root);

        // Assert
        Should.Throw<ArgumentNullException>(() => git.RunAll(null!)).ParamName.ShouldBe("options");
    }

    // Trigger: A test deletes the repository folder after opening it, then runs RunAll on the stored instance, so
    //          there is nothing left to read.
    // Behavior: RunAll does not swallow the error or collect it into a result: it throws the exception that every check
    //           throws when it is called by itself, unchanged.
    // Assertion: Exactly an InvalidOperationException, with no inner exception, whose message equals the one
    //            LibGit2Sharp gives for opening that folder.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_RepositoryDeletedAfterOpen_ThrowsTheCheckExceptionUnchanged()
    {
        // Arrange
        var repo = TempRepo.Create();
        var root = repo.Root;
        GitAssert git;
        using (repo)
        {
            git = GitAssert.Open(root);
        }

        var libGit2SharpMessage = Should.Throw<RepositoryNotFoundException>(() => new Repository(root)).Message;

        // Assert
        var exception = Should.Throw<InvalidOperationException>(() => git.RunAll());
        exception.GetType().ShouldBe(typeof(InvalidOperationException));
        exception.InnerException.ShouldBeNull();
        exception.Message.ShouldBe(libGit2SharpMessage);
    }

    // Trigger: A test deletes the repository folder after opening it, then runs RunAll with every check skipped.
    // Behavior: RunAll opens the repository even when it has no check to run, so a repository that is gone is never
    //           called healthy.
    // Assertion: An InvalidOperationException.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_RepositoryDeletedAndEveryCheckSkipped_Throws()
    {
        // Arrange
        GitAssert git;
        using (var repo = TempRepo.Create())
        {
            git = GitAssert.Open(repo.Root);
        }

        var options = new RunAllOptions { Skip = Enum.GetValues<GitCheck>() };

        // Assert
        Should.Throw<InvalidOperationException>(() => git.RunAll(options));
    }

    // Trigger: A test author casts a RunAll result's Results and Failures to writable lists and puts another check's
    //          result in the first place of each.
    // Behavior: Both lists refuse the change, so a result stored or shared between tests keeps what the checks found.
    // Assertion: Setting the first element of either list throws NotSupportedException, and each list still holds
    //            the results it held.
    [Fact]
    public void Create_ResultsAndFailuresCastToWritableLists_RefuseChange()
    {
        // Arrange
        var healthy = CheckResult.Healthy("HealthyRule");
        var failing = CheckResult.Failing(
            "FailingRule", "1 path found.", [Finding.Of(new GitPath("a.txt"))],
            [FixStep.WithPaths("Fix:", "git add")], [new GitPath("a.txt")]);
        var result = RunAllResult.Create(
            new ChecksRun([healthy, failing], Skipped: [], Folders: [], Limited: []), trackedFileCount: 0, TimeSpan.Zero);
        var results = (IList<CheckResult>)result.Results;
        var failures = (IList<CheckResult>)result.Failures;

        // Assert
        Should.Throw<NotSupportedException>(() => results[0] = failing);
        Should.Throw<NotSupportedException>(() => failures[0] = healthy);
        result.Results.ShouldBe([healthy, failing]);
        result.Failures.ShouldBe([failing]);
    }
}
