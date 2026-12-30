using System.Text.Json;

using GitAssertions.Logging;
using GitAssertions.Tests.Infrastructure;

using Meziantou.Framework;

namespace GitAssertions.Tests.Logging;

/// <summary>
/// Pins what <see cref="LoggedGitAssert"/>, of the package GitAssertions.Logging, writes to its log for a run of
/// <see cref="GitAssert.RunAll()"/>, and that the log never changes what the test gets. Each test has a log folder of
/// its own, so none of them writes to the log of the machine it runs on.
/// </summary>
/// <remarks>The tests are few on purpose: a mistake here costs a log entry, not a wrong answer about a repository.</remarks>
public sealed class LoggedGitAssertTests
{
    /// <summary>How many runs write to one log at the same time: enough to overlap, few enough to stay quick.</summary>
    private const int ParallelRunCount = 16;

    // Trigger: An agent leaves a new file unstaged, and the repository's own test runs the checks with the log on.
    // Behavior: The test gets the failing result, and the log holds the start and the end of the run, with what the
    //           checks said, the branch, and what the run cost.
    // Assertion: Two entries with one RunId, started and finished; the second is on main, unhealthy, with one tracked
    //            file, new.txt under NoUntrackedFiles, the report's first line, and a time and a memory above zero.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_UntrackedFile_LogsStartAndFinishWithTheReport()
    {
        // Arrange
        using var logFolder = TemporaryDirectory.Create();
        using var repo = TempRepo.Create();
        repo.AddFile("new.txt");

        // Act
        var result = LoggedGitAssert.RunAll(repo.Root, new RunAllOptions(), logFolder);

        // Assert
        result.IsHealthy.ShouldBeFalse();

        var entries = ReadEntries(logFolder);
        entries.Select(static entry => Text(entry, "Event")).ShouldBe(["started", "finished"]);
        Text(entries[1], "RunId").ShouldBe(Text(entries[0], "RunId"));

        var finished = entries[1];
        Text(finished, "Repo").ShouldBe(repo.Root);
        Text(finished, "Branch").ShouldBe("main");
        finished.GetProperty("Healthy").GetBoolean().ShouldBeFalse();
        finished.GetProperty("TrackedFiles").GetInt32().ShouldBe(1);
        finished.GetProperty("DurationMs").GetDouble().ShouldBeGreaterThan(0);
        finished.GetProperty("AllocatedKB").GetInt64().ShouldBeGreaterThan(0);
        finished.GetProperty("Files").GetProperty("NoUntrackedFiles")[0].GetString().ShouldBe("new.txt");
        finished.GetProperty("Report")[0].GetString().ShouldBe("1 of 6 Git checks failed.");
    }

    // Trigger: The path in a test points at a folder that is no repository, so the checks throw.
    // Behavior: The test gets the same exception as without the log, and the log holds it.
    // Assertion: An ArgumentException; two entries, started and failed, and the first line of the logged exception
    //            holds "is not a Git repository".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_FolderWithoutRepository_LogsTheExceptionAndThrowsIt()
    {
        // Arrange
        using var logFolder = TemporaryDirectory.Create();
        using var folder = TemporaryDirectory.Create();

        // Act
        Should.Throw<ArgumentException>(() => LoggedGitAssert.RunAll(folder, new RunAllOptions(), logFolder));

        // Assert
        var entries = ReadEntries(logFolder);
        entries.Select(static entry => Text(entry, "Event")).ShouldBe(["started", "failed"]);
        entries[1].GetProperty("Exception")[0].GetString()!.ShouldContain("is not a Git repository");
    }

    // Trigger: The log cannot be written, here because a file stands where its folder should be.
    // Behavior: The test gets its result as if there were no log.
    // Assertion: The result of a clean repository is healthy, and nothing is thrown.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_LogCannotBeWritten_ReturnsTheResult()
    {
        // Arrange
        using var folder = TemporaryDirectory.Create();
        var file = folder.CreateTextFile("not-a-folder", "");
        using var repo = TempRepo.Create();

        // Act
        var result = LoggedGitAssert.RunAll(repo.Root, new RunAllOptions(), file);

        // Assert
        result.IsHealthy.ShouldBeTrue();
    }

    // Trigger: Several test projects check their repositories at the same moment, and all write to the one log.
    // Behavior: No entry is lost or mixed up with another.
    // Assertion: The log reads as whole entries, and each of the 16 runs has its started and its finished one.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_ManyRunsAtOnce_KeepsEveryEntryWhole()
    {
        // Arrange
        using var logFolder = TemporaryDirectory.Create();
        using var repo = TempRepo.Create();
        var root = repo.Root;
        string log = logFolder;

        // Act
        Parallel.For(
            0,
            ParallelRunCount,
            new ParallelOptions { CancellationToken = TestContext.Current.CancellationToken },
            _ => LoggedGitAssert.RunAll(root, new RunAllOptions(), log));

        // Assert
        var runs = ReadEntries(logFolder).GroupBy(static entry => Text(entry, "RunId")).ToList();
        runs.Count.ShouldBe(ParallelRunCount);
        runs.ShouldAllBe(static run =>
            run.Select(static entry => Text(entry, "Event")).SequenceEqual(new[] { "started", "finished" }));
    }

    /// <summary>
    /// Every entry in the folder, in the order written. The folder can hold two files, one for each day, when a test
    /// runs across midnight.
    /// </summary>
    private static List<JsonElement> ReadEntries(string logFolder)
    {
        var entries = new List<JsonElement>();
        foreach (var file in Directory.GetFiles(logFolder, "runs-*.log").Order(StringComparer.Ordinal))
        {
            var reader = new Utf8JsonReader(
                File.ReadAllBytes(file),
                new JsonReaderOptions { AllowMultipleValues = true });
            while (reader.Read())
            {
                entries.Add(JsonElement.ParseValue(ref reader));
            }
        }

        return entries;
    }

    private static string? Text(JsonElement entry, string field)
    {
        return entry.GetProperty(field).GetString();
    }
}
