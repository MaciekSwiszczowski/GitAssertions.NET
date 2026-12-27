using GitAssertions.Tests.Infrastructure;

using LibGit2Sharp;

namespace GitAssertions.Tests;

/// <summary>
/// Pins <see cref="GitAssert.RunAll"/>. It runs the five checks one after another, and a failing check does not stop
/// the ones after it. It reports every result, healthy ones included, and the failing ones again in
/// <see cref="RunAllResult.Failures"/> and in one message.
/// </summary>
/// <remarks>
/// The scenarios of each check are pinned by its own tests and not repeated here. The one exception is a repository
/// with no commits, which goes through every check at once.
/// <para>
/// Three tests end in a snapshot (<see cref="CheckResultSnapshot"/>) and assert nothing else. The healthy ones share
/// RunAll.IsHealthy.verified.txt. The other two are value tests, because a snapshot cannot show what they pin: an
/// exception that passes through, and a result that cannot be changed after it is made.
/// </para>
/// </remarks>
public sealed class RunAllTests
{
    // Trigger: An agent finishes its work and leaves the repository exactly as it was committed.
    // Behavior: Every check passes, so RunAll is healthy and says so in one line.
    // Assertion: The shared healthy snapshot: five healthy results in the spec's order, no failures, and the message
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
    // Assertion: The shared healthy snapshot: five healthy results in the spec's order, no failures, and the message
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
    // Behavior: Two checks fail and the three after them still run and pass. RunAll lists the two failures and prints
    //           the spec's RunAll example: a header, then each failing check's own message, unchanged.
    // Assertion: The snapshot shows five results, NoUntrackedFiles and NoUnstagedChanges unhealthy with their files and
    //            the other three healthy, the two failures, and the message of the spec's example, character for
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

    // Trigger: A test deletes the repository folder after opening it, then runs RunAll on the stored instance, so
    //          every check fails to read it.
    // Behavior: RunAll does not swallow the error or collect it into a result: it throws the exception of the first
    //           check to fail, unchanged, as that check throws it when called on its own. That the checks after it never
    //           start cannot be seen from outside, because each of them would throw the same exception.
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
            "FailingRule", "1 path found.", [FailureEntry.Path("a.txt")],
            [FixStep.WithPaths("Fix:", "git add")], ["a.txt"]);
        var result = RunAllResult.Create([healthy, failing]);
        var results = (IList<CheckResult>)result.Results;
        var failures = (IList<CheckResult>)result.Failures;

        // Assert
        Should.Throw<NotSupportedException>(() => results[0] = failing);
        Should.Throw<NotSupportedException>(() => failures[0] = healthy);
        result.Results.ShouldBe([healthy, failing]);
        result.Failures.ShouldBe([failing]);
    }
}
