using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;

using Meziantou.Framework;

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
/// <item>A missing or too old git fails the test with a message that says to install or update it.</item>
/// <item>On Windows the runner starts the real <c>git.exe</c>, not the launcher in front of it.</item>
/// </list>
/// </summary>
/// <remarks>
/// The tests that run git are tagged <see cref="TestCategories.Integration"/>. The ones that read only the runner's own
/// values are not.
/// </remarks>
public sealed partial class GitCliTests
{
    private const string FixtureAuthor = "GitAssertions Tests <tests@gitassertions.invalid>";

    private const string NeedsWindows = "Only Windows has a launcher in front of the real git.";

    private const string NeedsLinuxOrMacOs = "On Windows the runner looks for the real git behind the launcher.";

    [GeneratedRegex(@"\(PID (?<pid>\d+)\)")]
    private static partial Regex ProcessIdInMessage { get; }

    /// <summary>The gate of the tests for one platform: xUnit reads it before each of them runs.</summary>
    public static bool IsWindows => OperatingSystem.IsWindows();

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

    // Trigger: A test author runs git from inside a git hook, or a shell where GIT_DIR, GIT_INDEX_FILE, and other GIT_
    //          variables are set, which would send the command to another repository.
    // Behavior: The runner removes every inherited variable whose name starts with GIT_, and nothing else, so
    //           GITHUB_ACTIONS and PATH reach git as they are.
    // Assertion: The three GIT_ names are in the environment with no value, and PATH and GITHUB_ACTIONS are not in it.
    [Fact]
    public void CreateEnvironment_InheritedGitVariables_AreRemovedAndNothingElseIsTouched()
    {
        // Act
        var environment = GitCli.CreateEnvironment(
            ["GIT_DIR", "GIT_INDEX_FILE", "git_work_tree", "GITHUB_ACTIONS", "PATH"],
            "empty-config-home",
            TempRepo.GitCliSignature);

        // Assert
        environment.Where(static pair => pair.Value is null).Select(static pair => pair.Key)
            .ShouldBe(["GIT_DIR", "GIT_INDEX_FILE", "git_work_tree"], ignoreOrder: true);
        environment.Keys.ShouldNotContain("GITHUB_ACTIONS");
        environment.Keys.ShouldNotContain("PATH");
    }

    // Trigger: A test author runs git on Windows from a shell, or on a machine, where MSYSTEM is set and git's own
    //          folders are not on PATH.
    // Behavior: The runner removes it. The real git puts those folders on PATH only when MSYSTEM is not set, and without
    //           them it finds neither the `true` that stands in for an editor nor the `sh` that runs an alias:
    //           https://github.com/git-for-windows/git/blob/v2.32.0.windows.1/compat/mingw.c#L3364-L3386
    // Assertion: MSYSTEM is in the environment with no value, whatever its letter case.
    [Theory]
    [InlineData("MSYSTEM")]
    [InlineData("msystem")]
    public void CreateEnvironment_InheritedMsystem_IsRemoved(string inheritedName)
    {
        // Act
        var environment = GitCli.CreateEnvironment([inheritedName], "empty-config-home", TempRepo.GitCliSignature);

        // Assert
        environment.Where(static pair => pair.Value is null).Select(static pair => pair.Key).ShouldBe([inheritedName]);
    }

    // Trigger: A test author runs git while GIT_EDITOR and GIT_AUTHOR_NAME are inherited from the shell, and signs the
    //          commits with a name, an email, and a date in a time zone other than UTC.
    // Behavior: The runner's own values win over inherited ones, and set everything the isolation needs: no system
    //           config or attributes, an empty XDG folder, no prompt, no editor, no optional locks, and the signature's
    //           author and committer with its date and offset.
    // Assertion: The values the runner sets, other than the null device it names as the global config, are exactly
    //            these thirteen.
    [Fact]
    public void CreateEnvironment_InheritedVariableTheRunnerSets_KeepsTheRunnersValue()
    {
        // Arrange
        var signature = new GitSignature(
            "Fixture", "fixture@example.com", new DateTimeOffset(2021, 6, 30, 12, 0, 0, TimeSpan.FromHours(2)));

        // Act
        var environment = GitCli.CreateEnvironment(["GIT_EDITOR", "GIT_AUTHOR_NAME"], "empty-config-home", signature);

        // Assert
        environment.Where(static pair => pair.Value is not null && pair.Key != "GIT_CONFIG_GLOBAL")
            .OrderBy(static pair => pair.Key, StringComparer.Ordinal)
            .Select(static pair => $"{pair.Key}={pair.Value}")
            .ShouldBe(
            [
                "GIT_ATTR_NOSYSTEM=1",
                "GIT_AUTHOR_DATE=2021-06-30T12:00:00+02:00",
                "GIT_AUTHOR_EMAIL=fixture@example.com",
                "GIT_AUTHOR_NAME=Fixture",
                "GIT_COMMITTER_DATE=2021-06-30T12:00:00+02:00",
                "GIT_COMMITTER_EMAIL=fixture@example.com",
                "GIT_COMMITTER_NAME=Fixture",
                "GIT_CONFIG_NOSYSTEM=1",
                "GIT_EDITOR=true",
                "GIT_OPTIONAL_LOCKS=0",
                "GIT_SEQUENCE_EDITOR=true",
                "GIT_TERMINAL_PROMPT=0",
                "XDG_CONFIG_HOME=empty-config-home",
            ]);
    }

    // Trigger: A test author runs git on Windows or on Linux.
    // Behavior: The global config is replaced by the platform's null device, a file that is always empty, because
    //           GIT_CONFIG_GLOBAL needs a path and git reads no config from the null device.
    // Assertion: GIT_CONFIG_GLOBAL is NUL or /dev/null. That git then reads no global config is pinned end to end by
    //            the config listing test above.
    [Fact]
    public void CreateEnvironment_Always_PointsTheGlobalConfigAtTheNullDevice()
    {
        // Act
        var environment = GitCli.CreateEnvironment([], "empty-config-home", TempRepo.GitCliSignature);

        // Assert
        environment["GIT_CONFIG_GLOBAL"].ShouldBeOneOf(["NUL", "/dev/null"]);
    }

    // Trigger: A test author runs the integration tests on a machine with git 2.32 or later, which is the first
    //          version that reads GIT_CONFIG_GLOBAL, whatever its vendor suffix.
    // Behavior: The runner accepts it and reports the version.
    // Assertion: The returned version has the major, minor, and patch of the output, and the suffix is dropped.
    [Theory]
    [InlineData("git version 2.32.0", 2, 32, 0)]
    [InlineData("git version 2.56.0.windows.4", 2, 56, 0)]
    [InlineData($"git version 3.0.1{Lf}", 3, 0, 1)]
    public void RequireSupported_GitFrom2_32_ReturnsItsVersion(string output, int major, int minor, int patch)
    {
        // Act
        var version = GitCli.RequireSupported(output);

        // Assert
        version.ShouldBe(new Version(major, minor, patch));
    }

    // Trigger: A test author runs the integration tests on a machine with git 2.31, which ignores GIT_CONFIG_GLOBAL
    //          and would read the user's own global config.
    // Behavior: The test fails, and the message says which version it found and to update git, instead of letting the
    //           tests read the user's config.
    // Assertion: An InvalidOperationException whose message holds "git 2.31.1 is older than 2.32" and "Update git".
    [Fact]
    public void RequireSupported_GitOlderThan2_32_ThrowsSayingToUpdateGit()
    {
        // Assert
        var exception =
            Should.Throw<InvalidOperationException>(static () => GitCli.RequireSupported("git version 2.31.1"));
        exception.Message.ShouldContain("git 2.31.1 is older than 2.32");
        exception.Message.ShouldContain("Update git");
    }

    // Trigger: A test author runs the integration tests, and what answers to "git --version" is not a git.
    // Behavior: The test fails, and the message quotes what was printed, and says which git to install and where.
    // Assertion: The InvalidOperationException's whole message, the quoted output, the minimum version and the URL.
    [Fact]
    public void RequireSupported_OutputWithoutAVersion_ThrowsSayingToInstallGit()
    {
        // Assert
        var exception = Should.Throw<InvalidOperationException>(static () => GitCli.RequireSupported("hello world"));
        exception.Message.ShouldBe(
            "Could not read the git version from \"hello world\". Install git 2.32 or later: "
            + "https://git-scm.com/downloads");
    }

    // Trigger: A test author runs the integration tests on a machine, or a CI image, with no git on PATH.
    // Behavior: The test fails, and the message says git was not found and to install it. It is never skipped, so the
    //           layer cannot drop out of a run unnoticed.
    // Assertion: An InvalidOperationException whose message holds "was not found on PATH" and "Install git 2.32".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task ProbeAsync_ExecutableNotOnPath_ThrowsSayingToInstallGit()
    {
        // Act
        var exception = await Should.ThrowAsync<InvalidOperationException>(
            static async () => await GitCli.ProbeAsync("git-that-is-not-installed"));

        // Assert
        exception.Message.ShouldContain("\"git-that-is-not-installed\" was not found on PATH");
        exception.Message.ShouldContain("Install git 2.32");
    }

    // Trigger: What answers to "git" is a file that exists but cannot be run, here a text file, as a wrong entry on
    //          PATH or a broken install can leave.
    // Behavior: The runner does not report it as a missing git, whose message would send the test author to install a
    //           git that is there: the failure to start goes on as it is, with the system's own reason.
    // Assertion: A Win32Exception, not the InvalidOperationException a missing git gives.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task ProbeAsync_FileThatCannotRun_ThrowsTheStartFailure()
    {
        // Arrange
        using var folder = TemporaryDirectory.Create();
        string executable = folder.GetFullPath("not-a-program.txt");
        await File.WriteAllTextAsync(executable, $"text{Lf}", TestContext.Current.CancellationToken);

        // Act and assert
        await Should.ThrowAsync<Win32Exception>(async () => await GitCli.ProbeAsync(executable));
    }

    // Trigger: What answers to "git" starts but fails when asked for its version, as a broken install can. A program
    //          every system has, and that fails when asked, stands in for it: where on Windows, false elsewhere.
    // Behavior: The runner refuses it, and the error names the command and its exit code and says to install git.
    // Assertion: An InvalidOperationException whose message names the failed command, and says to install git
    //            2.32 or later, with the download page.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task FindProgramAsync_VersionCallFails_ThrowsSayingToInstallGit()
    {
        // Arrange
        var executable = OperatingSystem.IsWindows() ? "where" : "false";

        // Act
        var exception = await Should.ThrowAsync<InvalidOperationException>(
            async () => await GitCli.FindProgramAsync(executable));

        // Assert
        exception.Message.ShouldContain($"\"{executable} --version\" exited with code");
        exception.Message.ShouldContain("Install git 2.32 or later: https://git-scm.com/downloads");
    }

    // Trigger: A test author runs git on Windows, where the git on PATH is usually Git for Windows' launcher,
    //          Git\cmd\git.exe, which starts the real git and waits for it.
    // Behavior: The runner starts the real git itself, so a call costs one process instead of two.
    // Assertion: The program is the git.exe in libexec\git-core, the folder git keeps its own programs in and the
    //            launcher is never in: https://git-scm.com/docs/git#Documentation/git.txt---exec-pathltpathgt
    //            Windows only: elsewhere git has no launcher, and the test below covers it.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds, Skip = NeedsWindows, SkipUnless = nameof(IsWindows))]
    [Trait("Category", TestCategories.Integration)]
    public async Task FindProgramAsync_GitOnPathOnWindows_ReturnsTheRealGitNotTheLauncher()
    {
        // Act
        var program = await GitCli.FindProgramAsync("git");

        // Assert
        program.ShouldEndWith(@"\libexec\git-core\git.exe");
    }

    // Trigger: A test author runs git on Linux or macOS, where the git on PATH is the real one.
    // Behavior: The runner starts the git on PATH.
    // Assertion: The program is "git". Skipped on Windows, which the test above covers.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds, Skip = NeedsLinuxOrMacOs, SkipWhen = nameof(IsWindows))]
    [Trait("Category", TestCategories.Integration)]
    public async Task FindProgramAsync_GitOnPathOutsideWindows_ReturnsIt()
    {
        // Act
        var program = await GitCli.FindProgramAsync("git");

        // Assert
        program.ShouldBe("git");
    }

    // Trigger: A test author runs git on Windows, and the folder the git on PATH names as its exec path holds no
    //          git.exe, as with a git built for Cygwin, whose path is a Unix one. A script that answers as git does,
    //          and names its own folder, stands in for it.
    // Behavior: The runner starts the git on PATH, as it did before it looked for the real one, so the tests still run.
    // Assertion: The program is the script itself. Windows only: elsewhere the runner never looks for a git.exe.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds, Skip = NeedsWindows, SkipUnless = nameof(IsWindows))]
    public async Task FindProgramAsync_NoGitExeInTheExecPath_ReturnsTheGitOnPath()
    {
        // Arrange
        using var folder = TemporaryDirectory.Create();
        string script = folder.GetFullPath("git.cmd");
        await File.WriteAllTextAsync(
            script,
            $"@echo off{CrLf}"
            + $"if \"%1\"==\"--version\" echo git version 2.56.0{CrLf}"
            + $"if \"%1\"==\"--exec-path\" echo %~dp0{CrLf}",
            TestContext.Current.CancellationToken);

        // Act
        var program = await GitCli.FindProgramAsync(script);

        // Assert
        program.ShouldBe(script);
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
