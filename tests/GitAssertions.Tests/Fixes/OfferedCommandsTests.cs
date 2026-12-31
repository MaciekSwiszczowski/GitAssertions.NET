using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests.Fixes;

/// <summary>
/// Pins that a command offered by a failure message does its work. Such a command, <c>git add -- :/src/a.cs</c> for
/// example, is only text to the library: the person or the agent who reads the message may paste it into a terminal.
/// Each test here does the same. It takes the command out of a real message, runs it as printed with real git, and asks
/// git for the result.
/// <list type="bullet">
/// <item>A command with paths runs in the subfolder <c>src</c>, because the terminal may be open in any folder.</item>
/// <item>The command that finishes a merge, or another operation that stopped, has no path. It runs where git would open
/// an editor for the commit message, because an agent has no terminal to close one in.</item>
/// </list>
/// </summary>
/// <remarks>
/// These are value tests, not snapshots: the check runs only to print the command, and the check tests pin its message.
/// The names begin with every kind of character that a path in a command may begin with, because git reads some of them
/// as pathspec magic when they follow <c>:/</c>.
/// https://git-scm.com/docs/gitglossary#Documentation/gitglossary.txt-pathspec
/// </remarks>
public sealed class OfferedCommandsTests
{
    private const string Subfolder = "src";

    private const string Feature = "feature";

    private static readonly string[] Paths =
    [
        "src/a.cs",
        "docs/my notes.md",
        "docs/café.md",
        "école.txt",
        "1.txt",
        ".editorconfig",
        " space.txt",
        "+plus.txt",
        "-dash.txt",
        "_config.yml",
        ",comma.txt",
        "=equals.txt",
        "@types/index.d.ts",
    ];

    // Trigger: An agent works in src, new files are left all over the repository, and it pastes the offered git add there.
    // Behavior: Git reads each path from the root of the repository, whatever character it begins with, and adds it.
    // Assertion: git ls-files lists no untracked file.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_CommandRunInSubfolder_AddsEveryFile()
    {
        // Arrange
        using var repo = TempRepo.Create();
        AddFiles(repo);
        var message = GitAssert.Open(repo.Root).NoUntrackedFiles().Message;

        // Act
        await RunOfferedCommandAsync(repo, message);

        // Assert
        (await repo.GitAsync("ls-files", "--others", "--exclude-standard")).ShouldBeEmpty();
    }

    // Trigger: An agent works in src, a file there is edited and files elsewhere are deleted, and it pastes the
    //          offered git add there.
    // Behavior: Git stages the edit and every deletion, although the deleted paths match nothing on disk.
    // Assertion: git diff lists no unstaged change.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUnstagedChanges_CommandRunInSubfolder_StagesEveryChange()
    {
        // Arrange
        using var repo = TempRepo.Create();
        AddFiles(repo).Stage(Paths).Commit();
        foreach (var path in Paths.Skip(1))
        {
            repo.Delete(path);
        }

        repo.AddFile(Paths[0], $"edited{Lf}");
        var message = GitAssert.Open(repo.Root).NoUnstagedChanges().Message;

        // Act
        await RunOfferedCommandAsync(repo, message);

        // Assert
        (await repo.GitAsync("diff", "--name-only")).ShouldBeEmpty();
    }

    // Trigger: Files are staged in a new repository without a commit, and a rule for all of them comes later. An agent
    //          works in src and pastes the offered git rm --cached there, which takes files and whole folders.
    // Behavior: Git stops tracking every file that a rule matches, those in the folders included.
    // Assertion: git ls-files lists no tracked file that a rule matches.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_CommandRunInSubfolder_UntracksEveryFile()
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();
        AddFiles(repo).Stage(Paths).AddGitIgnore("*");
        var message = GitAssert.Open(repo.Root).NoTrackedIgnoredFiles().Message;

        // Act
        await RunOfferedCommandAsync(repo, message);

        // Assert
        (await repo.GitAsync("ls-files", "--cached", "--ignored", "--exclude-standard")).ShouldBeEmpty();
    }

    // Trigger: Files are committed and a rule for all of them comes later. An agent works in src and pastes the offered
    //          git check-ignore there, which takes files and whole folders.
    // Behavior: Git reads each path from the root of the repository, and names the rule that matches it.
    // Assertion: Git prints the rule in line 1 of .gitignore for each of the 13 entries: docs/ is one for its two
    //            files, and readme.txt is from the first commit.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_CheckIgnoreRunInSubfolder_NamesTheRuleOfEveryPath()
    {
        // Arrange
        using var repo = TempRepo.Create();
        AddFiles(repo).Stage(Paths).Commit().AddGitIgnore("*");
        var message = GitAssert.Open(repo.Root).NoTrackedIgnoredFiles().Message;

        // Act
        var output = await RunOfferedCommandAsync(repo, message);

        // Assert
        output.Split(Lf, StringSplitOptions.RemoveEmptyEntries)
            .Count(static line => line.StartsWith(".gitignore:1:*", StringComparison.Ordinal))
            .ShouldBe(13, output);
    }

    // Trigger: bin/ is committed and ignored afterwards, and then deleted from the disk. An agent pastes the offered
    //          git check-ignore.
    // Behavior: The rule bin/ matches only a folder, and nothing on disk says that bin was one. The slash at the end of
    //           the path does, so git names the rule.
    // Assertion: Git prints line 1 of .gitignore, the rule bin/, for the path :/bin/.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_CheckIgnoreForFolderGoneFromDisk_NamesTheRule()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("src/a.cs").AddFile("bin/app.dll").Stage("src/a.cs", "bin/app.dll").Commit().AddGitIgnore("bin/");
        Directory.Delete(Path.Combine(repo.Root, "bin"), recursive: true);
        var message = GitAssert.Open(repo.Root).NoTrackedIgnoredFiles().Message;

        // Act
        var output = await RunOfferedCommandAsync(repo, message);

        // Assert
        output.ShouldBe($".gitignore:1:bin/\t:/bin/{Lf}");
    }

    // Trigger: Git stops on a conflict. An agent resolves it, stages the file, and pastes the offered command.
    // Behavior: Git finishes the operation with the message it has prepared for the commit, and opens no editor. The
    //           editor of this repository fails at once, where a real one would keep the agent waiting. A cherry-pick
    //           and a revert open an editor only in a terminal, and a test has none, so for these two the test shows
    //           only that the command finishes them.
    // Assertion: The last commit has the prepared message: the one given to git merge, the one of the commit that was
    //            rebased or cherry-picked, or the one git writes for a revert.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData("merge -m \"Bring feature in\" feature", "Bring feature in")]
    [InlineData("rebase feature", "Change on main")]
    [InlineData("cherry-pick feature", "Change on feature")]
    [InlineData("revert feature", "Revert \"Change on feature\"")]
    public async Task NoOperationInProgress_CommandRunAfterConflictIsResolved_FinishesWithoutAnEditor(
        string stoppedCommand,
        string preparedMessage)
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.Diverge(
            Feature,
            onFeature: static branch => branch.AddFile(TempRepo.InitialFile, $"feature{Lf}").Stage(TempRepo.InitialFile),
            onMain: static branch => branch.AddFile(TempRepo.InitialFile, $"main{Lf}").Stage(TempRepo.InitialFile));
        await RunLineAsync(repo.Root, stoppedCommand);
        repo.AddFile(TempRepo.InitialFile, $"resolved{Lf}").Stage(TempRepo.InitialFile);
        await repo.GitAsync("config", "core.editor", "false");
        var message = GitAssert.Open(repo.Root).NoOperationInProgress().Message;

        // Act
        await RunWithRepositoryEditorAsync(repo, OfferedCommandOf(message));

        // Assert
        (await repo.GitAsync("log", "-1", "--format=%s")).ShouldBe($"{preparedMessage}{Lf}");
    }

    private static TempRepo AddFiles(TempRepo repo)
    {
        foreach (var path in Paths)
        {
            repo.AddFile(path);
        }

        return repo;
    }

    /// <summary>
    /// Runs the only command line of <paramref name="message"/> in <see cref="Subfolder"/>, as printed, and returns
    /// what git printed. It fails with what git said when git refuses the command.
    /// </summary>
    private static async Task<string> RunOfferedCommandAsync(TempRepo repo, string message)
    {
        var arguments = OfferedCommandOf(message)["git ".Length..];
        var run = await RunLineAsync(Path.Combine(repo.Root, Subfolder), arguments);

        run.ExitCode.ShouldBe(0, run.StandardError);
        return run.StandardOutput;
    }

    /// <summary>
    /// Runs <paramref name="command"/> as printed, with the editor that the config of the repository names, and throws
    /// with what git said when it fails. <see cref="GitCli"/> sets <c>GIT_EDITOR</c> on every call, and git prefers that
    /// variable to every config, so no editor would ever open. A git alias that begins with <c>!</c> runs its text in a
    /// shell, and that shell can remove the variable first.
    /// </summary>
    private static Task<string> RunWithRepositoryEditorAsync(TempRepo repo, string command)
    {
        return repo.GitAsync("-c", $"alias.offered=!unset GIT_EDITOR; {command}", "offered");
    }

    /// <summary>The only command line of <paramref name="message"/>, without its indentation.</summary>
    private static string OfferedCommandOf(string message)
    {
        return message.Split(Lf)
            .Single(static line => line.StartsWith("  git ", StringComparison.Ordinal))
            .Trim();
    }

    private static Task<GitRun> RunLineAsync(string folder, string arguments)
    {
        return GitCli.RunLineAsync(
            folder,
            arguments,
            TempRepo.GitCliSignature,
            TestContext.Current.CancellationToken);
    }
}
