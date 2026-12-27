using System.Runtime.CompilerServices;

using GitAssertions.Tests.Infrastructure;

using Meziantou.Framework;

namespace GitAssertions.Tests.Scripts;

/// <summary>
/// End-to-end scenarios against real Git. A scenario is two files in this folder and no code, because the test finds
/// every script here:
/// <list type="bullet">
/// <item><c>ScriptTests.&lt;Name&gt;.script.txt</c> builds a repository with the git CLI
/// (<see cref="GitScript"/>).</item>
/// <item><c>ScriptTests.&lt;Name&gt;.verified.txt</c> holds what git answers about the finished repository
/// (<see cref="GitQuestions"/>), a <c>---</c> line, and what RunAll must return for it. So one file shows whether the
/// library agrees with git.</item>
/// </list>
/// </summary>
/// <remarks>
/// Both names start with the name of this class, so the IDE nests the files under it, as it nests the verified files of
/// any snapshot test.
/// </remarks>
public sealed class ScriptTests
{
    private const string FilePrefix = nameof(ScriptTests) + ".";

    /// <summary>
    /// What the tests ask git after RunAll, about the same folder.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><c>git status --porcelain --untracked-files=all</c> shows untracked files (<c>??</c>), one by one, as
    /// NoUntrackedFiles lists them. It shows unstaged changes (<c>M</c> or <c>D</c> in the second column, or <c>A</c>
    /// for a file recorded with <c>git add -N</c>) and conflicts (<c>UU</c>, <c>AA</c>, <c>DU</c>, <c>UD</c>). The
    /// format is porcelain v1: git guarantees that it does not change between versions or with user config, and never
    /// translates it. https://git-scm.com/docs/git-status#_porcelain_format_version_1</item>
    /// <item><c>git ls-files -i -c --exclude-standard</c> shows tracked files that match an ignore rule, as
    /// NoTrackedIgnoredFiles does. <c>git status</c> does not show them. https://git-scm.com/docs/git-ls-files</item>
    /// </list>
    /// NoOperationInProgress has no machine-readable answer from git, so it is not asked.
    /// <para>
    /// Asking changes nothing RunAll read: <see cref="GitCli"/> sets <c>GIT_OPTIONAL_LOCKS=0</c>, so <c>git status</c>
    /// does not rewrite the index.
    /// </para>
    /// </remarks>
    private static readonly string[][] GitQuestions =
    [
        ["status", "--porcelain", "--untracked-files=all"],
        ["ls-files", "-i", "-c", "--exclude-standard"],
    ];

    public static TheoryData<string> Scripts => new(GitScript.NamesIn(ScriptDirectory(), FilePrefix));

    // Trigger: A person, or an agent, builds a repository with real git commands, as the script spells them out.
    // Behavior: RunAll reads the repository git left behind as git itself sees it, and reports what the scenario
    //           expects: healthy, or each broken rule with its message. Git's own answers about the same folder
    //           tell the same story, and so does each check when it is called by itself.
    // Assertion: Git's answers and the whole RunAll result match the script's verified file.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [MemberData(nameof(Scripts))]
    [Trait("Category", TestCategories.Integration)]
    public async Task RunAll_AfterScript_MatchesItsVerifiedFile(string script)
    {
        // Arrange
        var fileName = FilePrefix + script;
        using var directory = TemporaryDirectory.Create();
        await GitScript.PlayAsync(Path.Combine(ScriptDirectory(), fileName + GitScript.Extension), directory.FullPath);

        // Act
        var result = BothWays.RunAll(directory.FullPath);
        List<GitAnswer> gitAnswers = [];
        foreach (var question in GitQuestions)
        {
            gitAnswers.Add(new GitAnswer(
                $"git {string.Join(' ', question)}",
                await GitCli.RunAsync(
                    directory.FullPath, question, TempRepo.GitCliSignature, TestContext.Current.CancellationToken)));
        }

        // Assert
        await CheckResultSnapshot.VerifyScript(fileName, gitAnswers, result);
    }

    /// <summary>
    /// This folder in the source tree, where the scripts and their verified files sit beside this class.
    /// </summary>
    private static string ScriptDirectory([CallerFilePath] string sourceFile = "")
    {
        return Path.GetDirectoryName(sourceFile)!;
    }
}
