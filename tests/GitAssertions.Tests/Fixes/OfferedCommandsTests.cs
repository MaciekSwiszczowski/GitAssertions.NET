using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests.Fixes;

/// <summary>
/// Pins that a command offered by a failure message does its work in a subfolder of the repository. Such a command,
/// <c>git add -- :/src/a.cs</c> for example, is text that the reader of the message may paste into a terminal, open in
/// any folder. Each test takes the command out of a real message, runs it as printed with real git in <c>src</c>, and
/// asks git what is left to fix.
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
        const string commandStart = "  git ";
        var command = message.Split(Lf)
            .Single(static line => line.StartsWith(commandStart, StringComparison.Ordinal));

        var run = await GitCli.RunLineAsync(
            Path.Combine(repo.Root, Subfolder),
            command[commandStart.Length..],
            TempRepo.GitCliSignature,
            TestContext.Current.CancellationToken);

        run.ExitCode.ShouldBe(0, run.StandardError);
        return run.StandardOutput;
    }
}
