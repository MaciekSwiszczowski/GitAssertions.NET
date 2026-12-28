namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// Pins <see cref="GitEnvironment"/>, the environment variables every git call gets: which inherited ones are removed,
/// and which ones the runner sets. No test here runs git. That the variables work is pinned by
/// <see cref="GitCliTests"/>.
/// </summary>
public sealed class GitEnvironmentTests
{
    // Trigger: A test author runs git from inside a git hook, or a shell where GIT_DIR, GIT_INDEX_FILE, and other GIT_
    //          variables are set, which would send the command to another repository.
    // Behavior: The runner removes every inherited variable whose name starts with GIT_, and nothing else, so
    //           GITHUB_ACTIONS and PATH reach git as they are.
    // Assertion: The three GIT_ names are in the environment with no value, and PATH and GITHUB_ACTIONS are not in it.
    [Fact]
    public void Create_InheritedGitVariables_AreRemovedAndNothingElseIsTouched()
    {
        // Act
        var environment = GitEnvironment.Create(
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
    public void Create_InheritedMsystem_IsRemoved(string inheritedName)
    {
        // Act
        var environment = GitEnvironment.Create([inheritedName], "empty-config-home", TempRepo.GitCliSignature);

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
    public void Create_InheritedVariableTheRunnerSets_KeepsTheRunnersValue()
    {
        // Arrange
        var signature = new GitSignature(
            "Fixture", "fixture@example.com", new DateTimeOffset(2021, 6, 30, 12, 0, 0, TimeSpan.FromHours(2)));

        // Act
        var environment = GitEnvironment.Create(["GIT_EDITOR", "GIT_AUTHOR_NAME"], "empty-config-home", signature);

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
    //            GitCliTests.GitAsync_ConfigList_ReadsOnlyTheRepositoryAndTheCommandLine.
    [Fact]
    public void Create_Always_PointsTheGlobalConfigAtTheNullDevice()
    {
        // Act
        var environment = GitEnvironment.Create([], "empty-config-home", TempRepo.GitCliSignature);

        // Assert
        environment["GIT_CONFIG_GLOBAL"].ShouldBeOneOf(["NUL", "/dev/null"]);
    }
}
