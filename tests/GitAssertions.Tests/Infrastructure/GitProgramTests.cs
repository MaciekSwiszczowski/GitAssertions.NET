using System.ComponentModel;

using Meziantou.Framework;

namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// Pins <see cref="GitProgram"/>, which finds the git the runner starts:
/// <list type="bullet">
/// <item>A missing or too old git fails the test with a message that says to install or update it.</item>
/// <item>On Windows the runner starts the real <c>git.exe</c>, not the launcher in front of it.</item>
/// </list>
/// </summary>
/// <remarks>
/// Only the tests that need an installed git are tagged <see cref="TestCategories.Integration"/>.
/// </remarks>
public sealed class GitProgramTests
{
    private const string NeedsWindows = "Only Windows has a launcher in front of the real git.";

    private const string NeedsLinuxOrMacOs = "On Windows the runner looks for the real git behind the launcher.";

    /// <summary>The gate of the tests for one platform: xUnit reads it before each of them runs.</summary>
    public static bool IsWindows => OperatingSystem.IsWindows();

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
        var version = GitProgram.RequireSupported(output);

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
            Should.Throw<InvalidOperationException>(static () => GitProgram.RequireSupported("git version 2.31.1"));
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
        var exception =
            Should.Throw<InvalidOperationException>(static () => GitProgram.RequireSupported("hello world"));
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
            static async () => await GitProgram.ProbeAsync("git-that-is-not-installed"));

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
        await Should.ThrowAsync<Win32Exception>(async () => await GitProgram.ProbeAsync(executable));
    }

    // Trigger: What answers to "git" starts but fails when asked for its version, as a broken install can. A program
    //          every system has, and that fails when asked, stands in for it: where on Windows, false elsewhere.
    // Behavior: The runner refuses it, and the error names the command and its exit code and says to install git.
    // Assertion: An InvalidOperationException whose message names the failed command, and says to install git
    //            2.32 or later, with the download page.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task FindAsync_VersionCallFails_ThrowsSayingToInstallGit()
    {
        // Arrange
        var executable = OperatingSystem.IsWindows() ? "where" : "false";

        // Act
        var exception = await Should.ThrowAsync<InvalidOperationException>(
            async () => await GitProgram.FindAsync(executable));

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
    public async Task FindAsync_GitOnPathOnWindows_ReturnsTheRealGitNotTheLauncher()
    {
        // Act
        var program = await GitProgram.FindAsync("git");

        // Assert
        program.ShouldEndWith(@"\libexec\git-core\git.exe");
    }

    // Trigger: A test author runs git on Linux or macOS, where the git on PATH is the real one.
    // Behavior: The runner starts the git on PATH.
    // Assertion: The program is "git". Skipped on Windows, which the test above covers.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds, Skip = NeedsLinuxOrMacOs, SkipWhen = nameof(IsWindows))]
    [Trait("Category", TestCategories.Integration)]
    public async Task FindAsync_GitOnPathOutsideWindows_ReturnsIt()
    {
        // Act
        var program = await GitProgram.FindAsync("git");

        // Assert
        program.ShouldBe("git");
    }

    // Trigger: A test author runs git on Windows, and the folder the git on PATH names as its exec path holds no
    //          git.exe, as with a git built for Cygwin, whose path is a Unix one. A script that answers as git does,
    //          and names its own folder, stands in for it.
    // Behavior: The runner starts the git on PATH, as it did before it looked for the real one, so the tests still run.
    // Assertion: The program is the script itself. Windows only: elsewhere the runner never looks for a git.exe.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds, Skip = NeedsWindows, SkipUnless = nameof(IsWindows))]
    public async Task FindAsync_NoGitExeInTheExecPath_ReturnsTheGitOnPath()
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
        var program = await GitProgram.FindAsync(script);

        // Assert
        program.ShouldBe(script);
    }
}
