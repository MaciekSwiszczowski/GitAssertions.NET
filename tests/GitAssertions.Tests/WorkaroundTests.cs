using System.ComponentModel;
using System.Runtime.CompilerServices;

using CliWrap;

using GitAssertions.IgnoreRules;
using GitAssertions.Tests.Infrastructure;

using LibGit2Sharp;

namespace GitAssertions.Tests;

/// <summary>
/// Shows which workarounds of this repository are still needed. A workaround is code that is here only because a library
/// gives a wrong answer, or lacks something. Most are for libgit2, the C library inside LibGit2Sharp that reads the
/// repository for the checks: <see cref="MisreadIgnoreRuleWorkaround"/> is one.
/// <para>
/// Each test asks the library alone, with no code of this repository in between, and expects its wrong answer. So a test
/// here fails when a new version of the library is right, and that is good news. A comment in <c>src</c> that starts
/// with <c>Workaround</c> and the name of the test says what to delete. The test goes with it. All other tests stay,
/// because they pin what Git does.
/// </para>
/// </summary>
/// <remarks>The name of a test is the library and what it does wrong.</remarks>
public sealed class WorkaroundTests
{
    // Trigger: LibGit2Sharp is updated. Its libgit2 so far throws a "!" rule without a wildcard away when it finds no
    //          rule before it, in the same file, that it negates: https://github.com/libgit2/libgit2/issues/7284.
    // Behavior: libgit2 still calls the folder ignored. Git does not, because the last rule that matches decides.
    // Assertion: IsPathIgnored is true. The first row has both rules in one file, the second in two.
    [Theory]
    [InlineData("[Bb]in/", ".gitignore", "!/tools/bin/")]
    [InlineData("bin/", "tools/.gitignore", "!bin/")]
    public void LibGit2_DropsNegatedRule(string rule, string fileOfNegatedRule, string negatedRule)
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("tools/bin/run.cmd").AddFile(".gitignore", $"{rule}{Lf}");
        File.AppendAllText(Path.Combine(repo.Root, fileOfNegatedRule), $"{negatedRule}{Lf}");

        // Act
        var isIgnored = repo.Repo.Ignore.IsPathIgnored("tools/bin/");

        // Assert
        isIgnored.ShouldBeTrue(WorkaroundCanGo());
    }

    // Trigger: LibGit2Sharp is updated. Its libgit2 so far reads another rule from one with a typing error at its end,
    //          or joins it with the rule in the next line.
    // Behavior: libgit2 still ignores secrets/, and does not ignore logs/. To Git a rule that ends in a backslash
    //           matches nothing, a tab, a vertical tab and a form feed are part of the name, and each line is a rule.
    // Assertion: IsPathIgnored gives the wrong answer of the row.
    [Theory]
    [InlineData(@"secrets\", "secrets/", true)]
    [InlineData("secrets/\t", "secrets/", true)]
    [InlineData("secrets/\v", "secrets/", true)]
    [InlineData("secrets/\f", "secrets/", true)]
    [InlineData($@"secrets\{Lf}logs/", "logs/", false)]
    public void LibGit2_MisreadsRuleWithTypingError(string rules, string folder, bool wrongAnswer)
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile($"{folder}file.txt").AddFile(".gitignore", rules);

        // Act
        var isIgnored = repo.Repo.Ignore.IsPathIgnored(folder);

        // Assert
        isIgnored.ShouldBe(wrongAnswer, WorkaroundCanGo());
    }

    // Trigger: LibGit2Sharp is updated. Its libgit2 so far asks the rules about a file first, and only then about the
    //          folders above it.
    // Behavior: libgit2 still lets a "!" rule bring back a file whose folder is ignored. In Git nothing does:
    //           https://git-scm.com/docs/gitignore. The rule has a wildcard, because libgit2 would drop one without.
    // Assertion: IsPathIgnored is false for bin/keep.txt.
    [Fact]
    public void LibGit2_BringsBackFileInIgnoredFolder()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("bin/keep.txt").AddGitIgnore("bin/", "!*.txt");

        // Act
        var isIgnored = repo.Repo.Ignore.IsPathIgnored("bin/keep.txt");

        // Assert
        isIgnored.ShouldBeFalse(WorkaroundCanGo());
    }

    // Trigger: LibGit2Sharp is updated. Its libgit2 so far makes the same mistake when it lists the files of a
    //          repository. It looks into an ignored folder only when Git tracks a file there, here bin/tool.txt.
    // Behavior: libgit2 still lists bin/keep.txt as untracked. git status does not list it.
    // Assertion: The state of the file is NewInWorkdir.
    [Fact]
    public void LibGit2_ListsFileInIgnoredFolder()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("bin/tool.txt").Stage("bin/tool.txt").Commit();
        repo.AddFile("bin/keep.txt").AddGitIgnore("bin/", "!*.txt");

        // Act
        var status = repo.Repo.RetrieveStatus(new StatusOptions { RecurseUntrackedDirs = true });

        // Assert
        status["bin/keep.txt"].State.ShouldBe(FileStatus.NewInWorkdir, WorkaroundCanGo());
    }

    // Trigger: LibGit2Sharp is updated. Its libgit2 so far reads the paths that a walk is limited to as patterns when it
    //          reports a folder, although DisablePathSpecMatch tells it not to.
    // Behavior: libgit2 still misses the repository in src/[id]/lib/, because [id] stands for one letter there. It finds
    //           the one in src/id/lib/, so the walk itself works.
    // Assertion: The two walks find src/id/lib/ and nothing else.
    [Fact]
    public void LibGit2_MissesRepositoryInFolderWithBrackets()
    {
        // Arrange
        using var repo = TempRepo.Create();
        Repository.Init(Path.Combine(repo.Root, "src", "[id]", "lib"));
        Repository.Init(Path.Combine(repo.Root, "src", "id", "lib"));
        repo.AddFile("src/[id]/lib/code.txt").AddFile("src/id/lib/code.txt");

        // Act
        string[] found = [.. UntrackedIn("src/[id]"), .. UntrackedIn("src/id")];

        // Assert
        found.ShouldBe(["src/id/lib/"], WorkaroundCanGo());

        IEnumerable<string> UntrackedIn(string folder)
        {
            return repo.Repo.RetrieveStatus(new StatusOptions
            {
                RecurseUntrackedDirs = true,
                PathSpec = [folder],
                DisablePathSpecMatch = true,
            }).Select(static entry => entry.FilePath);
        }
    }

    // Trigger: LibGit2Sharp is updated. So far it has no state for a file recorded with git add -N, which tells Git the
    //          name of a new file, but not its content.
    // Behavior: LibGit2Sharp still reports the file as a new one that was staged and then edited.
    // Assertion: The state of the file is NewInIndex and ModifiedInWorkdir, and nothing else.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    [Trait("Category", TestCategories.Integration)]
    public async Task LibGit2Sharp_HidesIntentToAdd()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("notes.txt");
        await repo.GitAsync("add", "-N", "notes.txt");

        // Act
        var state = repo.Repo.RetrieveStatus("notes.txt");

        // Assert
        state.ShouldBe(FileStatus.NewInIndex | FileStatus.ModifiedInWorkdir, WorkaroundCanGo());
    }

    // Trigger: CliWrap, which starts git for the tests, is updated. So far it puts an exception of its own around the
    //          one of the system when a program cannot be started.
    // Behavior: Only the inner exception still says for sure that the program was not found. The error code of the outer
    //           one is what the last call to the system left behind, so it can be right by accident.
    // Assertion: There is an inner exception, and it is the one of the system.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task CliWrap_WrapsExceptionOfTheSystem()
    {
        // Arrange
        var command = Cli.Wrap("gitassertions-no-such-program");

        // Act
        var exception = await Should.ThrowAsync<Win32Exception>(
            async () => await command.ExecuteAsync(TestContext.Current.CancellationToken));

        // Assert
        exception.InnerException.ShouldBeOfType<Win32Exception>(WorkaroundCanGo());
    }

    /// <summary>What a failed test here tells whoever updated the library.</summary>
    /// <param name="test">The running test; leave it to the compiler.</param>
    private static string WorkaroundCanGo([CallerMemberName] string test = "")
    {
        return $"The library is right now, so a workaround can go. Search src for \"{test}\": the comment there says "
               + "what to delete. If another row of this test still passes, the code is still needed.";
    }
}
