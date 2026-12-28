using System.Security.Cryptography;

using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests;

/// <summary>
/// Pins that the checks write nothing to the repository they read: every file under <c>.git</c> keeps its name and its
/// content, and none appears or goes away.
/// </summary>
/// <remarks>
/// Two ways to break this are known. The checks open the repository a second time with an index file that does not
/// exist, and that file must never come into being. And reading the status can rewrite the index, as <c>git status</c>
/// does, to remember the new timestamp of a file whose content is the same.
/// <para>
/// The safety test runs the checks. The control test runs none: it lets real git rewrite the index, which proves that
/// the repository here holds such a file. Without one, the safety test would pass for nothing.
/// </para>
/// <para>
/// These are value tests, not snapshots: the safety test runs the checks only to drive the library, and asserts
/// nothing about their results, which the check tests pin.
/// </para>
/// </remarks>
public sealed class ReadOnlyTests
{
    private const string IgnoredFile = "ignored.log";

    /// <summary>Any time other than the one the file was written at. It is fixed, so every run is the same.</summary>
    private static readonly DateTime NewTimestamp = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    // Trigger: A test author runs every check on a repository with an untracked file, an unstaged edit, a staged file,
    //          an ignored one, and a committed one that was saved again without a change.
    // Behavior: The checks only read, so .git holds the files it held before, with the same content: no new index, no
    //           index rewritten with the new timestamp, no lock, nothing gone.
    // Assertion: The path and hash of every file under .git are the same before and after Open, each check by itself,
    //            RunAll, and RunAll with MustBeIgnored.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task OpenAndEveryCheck_RepositoryWithChanges_LeaveGitFolderAsItWas()
    {
        // Arrange
        using var repo = await CreateRepositoryWithChangesAsync();
        var before = HashGitFolder(repo);

        // Act
        BothWays.RunAll(repo.Root);
        GitAssert.Open(repo.Root).RunAll(new RunAllOptions { MustBeIgnored = [IgnoredFile] });

        // Assert
        HashGitFolder(repo).ShouldBe(before);
    }

    // Trigger: A test author lets real git refresh the index of the same repository, as `git status` does on a
    //          developer's machine.
    // Behavior: Git finds the file with a new timestamp and the same content, and rewrites the index to remember the
    //           timestamp. The names of the files stay the same, so only their content shows it.
    // Assertion: One file under .git has a new hash, and it is the index.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task HashGitFolder_GitRefreshesTheIndex_ShowsThatTheIndexChanged()
    {
        // Arrange
        using var repo = await CreateRepositoryWithChangesAsync();
        var before = HashGitFolder(repo);

        // Act
        await RefreshIndexAsync(repo);

        // Assert
        HashGitFolder(repo).Except(before, StringComparer.Ordinal).ShouldHaveSingleItem().ShouldStartWith("index: ");
    }

    private static async Task<TempRepo> CreateRepositoryWithChangesAsync()
    {
        const string sameContent = "same-content.txt";

        var repo = TempRepo.Create();
        try
        {
            repo.AddGitIgnore("*.log").AddFile(sameContent).Stage(".gitignore", sameContent).Commit("Ignore logs");
            repo.AddFile("staged.txt").Stage("staged.txt");
            repo.AddFile("untracked.txt").AddFile(IgnoredFile).AddFile(TempRepo.InitialFile, $"changed{Lf}");

            // Git can rewrite an index that libgit2 wrote even when no file has a new timestamp (seen on Windows).
            // After this refresh, the new timestamp below is the only reason left to write it.
            await RefreshIndexAsync(repo);
            File.SetLastWriteTimeUtc(Path.Combine(repo.Root, sameContent), NewTimestamp);
            return repo;
        }
        catch
        {
            repo.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Refreshes the index with real git. Not with <c>git status</c>: <see cref="GitCli"/> sets
    /// <c>GIT_OPTIONAL_LOCKS=0</c>, which keeps it from writing. With <c>-q</c>, the unstaged edit is not an error:
    /// https://git-scm.com/docs/git-update-index
    /// </summary>
    private static Task<string> RefreshIndexAsync(TempRepo repo)
    {
        return repo.GitAsync("update-index", "-q", "--refresh");
    }

    /// <summary>Each file under <c>.git</c> as <c>path: hash of the content</c>, sorted by path.</summary>
    private static string[] HashGitFolder(TempRepo repo)
    {
        var gitFolder = Path.Combine(repo.Root, ".git");
        return
        [
            .. Directory.EnumerateFiles(gitFolder, "*", SearchOption.AllDirectories)
                .Order(StringComparer.Ordinal)
                .Select(path => $"{Path.GetRelativePath(gitFolder, path)}: {HashFile(path)}"),
        ];
    }

    private static string HashFile(string path)
    {
        return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    }
}
