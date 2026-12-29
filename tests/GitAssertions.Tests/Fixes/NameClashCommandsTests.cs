using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests.Fixes;

/// <summary>
/// Pins that the commands in the message of a failing <see cref="GitAssert.NoNameClashes"/> do their work, also on
/// Windows and macOS, where the disk holds only one of two names that differ in letter case. Each test commits such
/// names, lets real git write them to the disk as a clone does, and runs the commands of the message in the root of the
/// repository, with a name in place of the <c>&lt;new name&gt;</c> that the reader has to choose.
/// </summary>
/// <remarks>
/// These are value tests, not snapshots: the check runs only to print the commands, and the check tests pin its
/// message.
/// </remarks>
public sealed class NameClashCommandsTests
{
    /// <summary>
    /// The names that are tracked, and those that are tracked after the commands, each separated by a space.
    /// </summary>
    public static TheoryData<string, string> Clashes => new()
    {
        { "Notes.txt notes.txt", "notes.txt readme.txt renamed" },
        { "Docs docs/a.txt docs/sub/b.txt", "Docs readme.txt renamed/a.txt renamed/sub/b.txt" },
        // The other way round, git writes the folder first and then the file over it.
        { "docs Docs/a.txt", "docs readme.txt renamed/a.txt" },
        { "src/a.txt Src/b.txt", "readme.txt src/a.txt src/b.txt" },
        { "src/a.txt src/sub/b.txt Src/sub/c.txt", "readme.txt src/a.txt src/sub/b.txt src/sub/c.txt" },
    };

    // Trigger: A developer clones a repository with clashing names, and an agent runs the commands that the check
    //          offers.
    // Behavior: The names no longer clash, and no file has lost its text: on the disk each one is what the index says.
    // Assertion: Git tracks the expected names, with the same blobs as before, and lists no unstaged change. The check
    //            is healthy.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [MemberData(nameof(Clashes))]
    public async Task NoNameClashes_CommandsRunInRoot_EndTheClashAndLoseNoFile(string tracked, string expected)
    {
        // Arrange
        using var repo = TempRepo.Create();
        await repo.TrackAsync(tracked.Split(' '));
        await repo.GitAsync("commit", "-m", "Add clashing names");
        await repo.GitAsync("reset", "--hard");
        var blobs = await BlobsAsync(repo);
        var git = GitAssert.Open(repo.Root);

        // Act
        await RunOfferedCommandsAsync(repo, git.NoNameClashes().Message);

        // Assert
        (await repo.GitAsync("ls-files")).Split(Lf, StringSplitOptions.RemoveEmptyEntries)
            .ShouldBe(expected.Split(' '));
        (await BlobsAsync(repo)).ShouldBe(blobs);
        (await repo.GitAsync("diff", "--name-only")).ShouldBeEmpty();
        git.NoNameClashes().IsHealthy.ShouldBeTrue();
    }

    /// <summary>The ID of the content of every tracked file, sorted, without the names.</summary>
    private static async Task<string[]> BlobsAsync(TempRepo repo)
    {
        // A line is "<mode> <ID> <stage>", a tab, and the path.
        return
        [
            .. (await repo.GitAsync("ls-files", "--stage")).Split(Lf, StringSplitOptions.RemoveEmptyEntries)
                .Select(static line => line.Split(' ')[1])
                .Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>
    /// Runs every command line of <paramref name="message"/> in order. It fails with what git said when git refuses
    /// one.
    /// </summary>
    private static async Task RunOfferedCommandsAsync(TempRepo repo, string message)
    {
        const string commandStart = "  git ";
        foreach (var command in message.Split(Lf)
                     .Where(static line => line.StartsWith(commandStart, StringComparison.Ordinal)))
        {
            var run = await GitCli.RunLineAsync(
                repo.Root,
                command[commandStart.Length..].Replace("<new name>", "renamed", StringComparison.Ordinal),
                TempRepo.GitCliSignature,
                TestContext.Current.CancellationToken);
            run.ExitCode.ShouldBe(0, $"{command}: {run.StandardError}");
        }
    }
}
