using System.Diagnostics;
using System.Text.RegularExpressions;

// An alias, not "using LibGit2Sharp;": that namespace has its own Version, which hides System.Version here.
using FileStatus = LibGit2Sharp.FileStatus;

namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// Pins <see cref="GitCli"/>, the runner that sets up scenarios with the real git CLI:
/// <list type="bullet">
/// <item>A command run in a <see cref="TempRepo"/> changes what libgit2 reads.</item>
/// <item>Git is cut off from the machine's and the user's config, as <see cref="LibGit2Isolation"/> cuts off
/// libgit2.</item>
/// <item>A command that fails, or runs longer than its timeout, fails the test with a message that says what
/// ran.</item>
/// </list>
/// Which git it starts is in <see cref="GitProgramTests"/>, and the variables it sets are in
/// <see cref="GitEnvironmentTests"/>.
/// </summary>
/// <remarks>Every test here runs git, so each is tagged <see cref="TestCategories.Integration"/>.</remarks>
public sealed partial class GitCliTests
{
    private const string FixtureAuthor = "GitAssertions Tests <tests@gitassertions.invalid>";

    [GeneratedRegex(@"\(PID (?<pid>\d+)\)")]
    private static partial Regex ProcessIdInMessage { get; }

    // Trigger: A test author adds a new file to a TempRepo, and has git stage it, because the scenario needs a step
    //          libgit2 cannot do.
    // Behavior: The git command changes the repository on disk, and the libgit2 handle the TempRepo holds reads the
    //           change.
    // Assertion: The path's status reads NewInIndex.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    [Trait("Category", TestCategories.Integration)]
    public async Task GitAsync_AddNewFile_ChangesStatusToNewInIndex()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("new.txt");

        // Act
        await repo.GitAsync("add", "new.txt");

        // Assert
        repo.Repo.RetrieveStatus("new.txt").ShouldBe(FileStatus.NewInIndex);
    }

    // Trigger: A test author has git commit in a TempRepo, with no author or committer given, on a machine whose own
    //          Git config names someone else.
    // Behavior: The commit carries the fixed author and committer, with the fixed date, so it is the same on every
    //           machine.
    // Assertion: The log line reads the fixture name, email, and date twice, once for the author and once for the
    //            committer. The date is the Unix time 1577880000, noon UTC on 2020-01-01, which every git version prints
    //            alike; the ISO form differs between versions (+00:00 or Z).
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    [Trait("Category", TestCategories.Integration)]
    public async Task GitAsync_Commit_UsesTheFixedAuthorAndCommitter()
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Act
        await repo.GitAsync("commit", "--allow-empty", "-m", "Empty");
        var log = await repo.GitAsync("log", "-1", "--date=unix", "--format=%an <%ae> %ad | %cn <%ce> %cd");

        // Assert
        log.TrimEnd().ShouldBe($"{FixtureAuthor} 1577880000 | {FixtureAuthor} 1577880000");
    }

    // Trigger: A test author runs git in a TempRepo on a machine with a system, global, or XDG Git config of its own,
    //          such as Git for Windows' core.autocrlf=true.
    // Behavior: Git reads none of them: the repository's own config and the runner's command-line values are all
    //           there is, so a scenario gives the same result on every machine.
    // Assertion: Every line of the config listing has the origin "command line:" or the repository's .git/config.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    [Trait("Category", TestCategories.Integration)]
    public async Task GitAsync_ConfigList_ReadsOnlyTheRepositoryAndTheCommandLine()
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Act
        var lines = await ConfigListAsync(repo);

        // Assert
        lines.ShouldNotBeEmpty();
        lines.ShouldAllBe(static line => line.StartsWith("command line:", StringComparison.Ordinal)
                                         || line.StartsWith("file:.git/config", StringComparison.Ordinal));
    }

    // Trigger: A test author runs git in a TempRepo, and expects no background maintenance, no fsmonitor process, no
    //          commit signing, and a main branch.
    // Behavior: The runner passes those five settings on the command line of every git call.
    // Assertion: The config listing's command-line entries are exactly gc.auto=0, maintenance.auto=false,
    //            core.fsmonitor=false, init.defaultbranch=main, and commit.gpgsign=false. The listing prints the
    //            variable name in lower case, https://git-scm.com/docs/git-config#_configuration_file
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    [Trait("Category", TestCategories.Integration)]
    public async Task GitAsync_ConfigList_HoldsTheFiveCommandLineValues()
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Act
        var lines = await ConfigListAsync(repo);

        // Assert
        lines.Where(static line => line.StartsWith("command line:", StringComparison.Ordinal))
            .Select(static line => line.Split('\t')[1].TrimEnd())
            .ShouldBe(
                [
                    "gc.auto=0",
                    "maintenance.auto=false",
                    "core.fsmonitor=false",
                    "init.defaultbranch=main",
                    "commit.gpgsign=false",
                ],
                ignoreOrder: true);
    }

    // Trigger: A test author has git commit with no message on the command line, so git would open an editor, here with
    //          an empty message allowed.
    // Behavior: The runner names `true` as the editor, which leaves the message as it is, so git never waits for a person
    //           and no editor window opens on the desktop.
    // Assertion: The commit is made, and its subject is empty.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    [Trait("Category", TestCategories.Integration)]
    public async Task GitAsync_CommitWithoutMessage_DoesNotWaitForAnEditor()
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Act
        await repo.GitAsync("commit", "--allow-empty", "--allow-empty-message");
        var subject = await repo.GitAsync("log", "-1", "--format=%s");

        // Assert
        subject.Trim().ShouldBeEmpty();
    }

    // Trigger: A test author runs a git command that fails, here one git does not have.
    // Behavior: The test fails with a message that names the command, its exit code, and what git said, so the author
    //           need not run it again by hand.
    // Assertion: An InvalidOperationException whose message holds "git no-such-command", "exited with code 1", and
    //            git's own "is not a git command".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    [Trait("Category", TestCategories.Integration)]
    public async Task GitAsync_FailingCommand_ThrowsNamingTheCommandItsExitCodeAndWhatGitSaid()
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Act
        var exception = await Should.ThrowAsync<InvalidOperationException>(
            async () => await repo.GitAsync("no-such-command"));

        // Assert
        exception.Message.ShouldContain("git no-such-command");
        exception.Message.ShouldContain("exited with code 1");
        exception.Message.ShouldContain("is not a git command");
    }

    // Trigger: A test author runs a git command that never ends, here an alias that sleeps for ten minutes, with a one
    //          second limit.
    // Behavior: The runner kills git and everything it started, waits until it is gone, and fails the test, so no
    //           process is left running on the machine.
    // Assertion: A TimeoutException whose message names the command and the process id, and no process has that id
    //            when the exception arrives.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    [Trait("Category", TestCategories.Integration)]
    public async Task RunAsync_CommandOutlivesTheTimeout_KillsGitAndThrowsTimeoutException()
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Act
        var exception = await Should.ThrowAsync<TimeoutException>(
            async () => await GitCli.RunAsync(
                repo.Root,
                ["-c", "alias.hang=!sleep 600", "hang"],
                TempRepo.GitCliSignature,
                TimeSpan.FromSeconds(1),
                TestContext.Current.CancellationToken));

        // Assert
        exception.Message.ShouldContain("git -c alias.hang=!sleep 600 hang");
        var processId = ProcessIdInMessage.Match(exception.Message);
        processId.Success.ShouldBeTrue(exception.Message);
        Should.Throw<ArgumentException>(() => Process.GetProcessById(int.Parse(processId.Groups["pid"].Value)));
    }

    // Trigger: A test author's token is cancelled, here a second after the call starts, while git runs a command that
    //          never ends, an alias that sleeps for ten minutes.
    // Behavior: The runner kills git and everything it started, and the call ends as cancelled, not as timed out, so the
    //           test reports its own end instead of a git that hung.
    // Assertion: An OperationCanceledException.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    [Trait("Category", TestCategories.Integration)]
    public async Task RunAsync_CallerCancels_KillsGitAndThrowsOperationCanceledException()
    {
        // Arrange
        using var repo = TempRepo.Create();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cancellation.CancelAfter(TimeSpan.FromSeconds(1));

        // Act and assert
        await Should.ThrowAsync<OperationCanceledException>(
            async () => await GitCli.RunAsync(
                repo.Root,
                ["-c", "alias.hang=!sleep 600", "hang"],
                TempRepo.GitCliSignature,
                cancellation.Token));
    }

    // Trigger: A test author runs a git command that writes 300,000 bytes to standard error, as git does with a
    //          line-ending warning for each of many files.
    // Behavior: The runner reads standard error while it reads standard output, so a full pipe never stops git, and
    //           the command finishes.
    // Assertion: The command returns, with nothing on standard output.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    [Trait("Category", TestCategories.Integration)]
    public async Task GitAsync_CommandFillsStandardErrorPipe_CompletesInsteadOfDeadlocking()
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Act
        var output = await repo.GitAsync("-c", "alias.noisy=!yes error | head -c 300000 >&2", "noisy");

        // Assert
        output.ShouldBeEmpty();
    }

    /// <summary>
    /// The lines of <c>git config --list --show-origin</c>: each setting git reads, with the place it read it from.
    /// </summary>
    private static async Task<string[]> ConfigListAsync(TempRepo repo)
    {
        var output = await repo.GitAsync("config", "--list", "--show-origin");
        return output.Split(LineBreak.Lf, StringSplitOptions.RemoveEmptyEntries);
    }
}
