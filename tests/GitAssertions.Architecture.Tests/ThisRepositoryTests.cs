using System.Reflection;

using GitAssertions.Logging;
using GitAssertions.Tests;
using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Architecture.Tests;

/// <summary>
/// Runs the library's own checks on this repository, the one these tests are built from, so an agent that leaves it in
/// a state a check reports fails the suite here first.
/// </summary>
/// <remarks>
/// This project does not cut libgit2 off from the machine's git config, as GitAssertions.Tests does, and it is a
/// project of its own because libgit2 settings are process-wide. A real repository must be read as <c>git status</c>
/// reads it, with the same core.autocrlf, or a CRLF file saved unchanged would read as modified. A user's own test
/// project sees the same config.
/// <para>
/// The same goes for a developer's global ignore file: a file only that file ignores is ignored here too, and CI, which
/// has no such file, reports it.
/// </para>
/// <para>
/// RunAll goes through <see cref="LoggedGitAssert"/>, which returns the same result and writes the run to the log of
/// this machine, <c>GitAssertions/runs-&lt;date&gt;.log</c> in the user's local app data.
/// </para>
/// </remarks>
public sealed class ThisRepositoryTests
{
    /// <summary>
    /// Longer than the default, for Ubuntu in WSL on a folder that Windows wrote. The index does not match the files
    /// there, so four of these tests read every file of the repository over a slow drive, all at the same time.
    /// </summary>
    private const int TimeoutMilliseconds = 2 * TestTimeouts.DefaultMilliseconds;

    /// <summary>
    /// The repository root, written into the test assembly by the test project file at build time, so the tests never
    /// search the disk for a .git folder and cannot end up checking some other repository.
    /// </summary>
    private static readonly string RepositoryRoot = typeof(ThisRepositoryTests).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(static attribute => string.Equals(attribute.Key, "RepositoryRoot", StringComparison.Ordinal))
        .Value!;

    // Trigger: An agent working on this repository creates a file and adds it neither to Git nor to .gitignore.
    // Behavior: The suite fails, and the failure names the file and the commands that fix it.
    // Assertion: The shared healthy snapshot: a healthy result with no files. On a failure, the received file holds
    //            the check's whole result.
    [Fact(Timeout = TimeoutMilliseconds)]
    public Task NoUntrackedFiles_ThisRepository_IsHealthy()
    {
        // Act
        var result = GitAssert.Open(RepositoryRoot).NoUntrackedFiles();

        // Assert
        return CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoUntrackedFiles), result);
    }

    // Trigger: An agent working on this repository edits or deletes a tracked file and does not stage the change.
    // Behavior: The suite fails, and the failure names the file and the commands that fix it.
    // Assertion: The shared healthy snapshot: a healthy result with no files. On a failure, the received file holds
    //            the check's whole result.
    [Fact(Timeout = TimeoutMilliseconds)]
    public Task NoUnstagedChanges_ThisRepository_IsHealthy()
    {
        // Act
        var result = GitAssert.Open(RepositoryRoot).NoUnstagedChanges();

        // Assert
        return CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoUnstagedChanges), result);
    }

    // Trigger: An agent working on this repository is handed a merge, pull, or rebase that stopped on a conflict, and
    //          leaves a conflicted file unresolved or resolved but not staged.
    // Behavior: The suite fails, and the failure names the file and the command that stages it once resolved.
    // Assertion: The shared healthy snapshot: a healthy result with no files. On a failure, the received file holds
    //            the check's whole result.
    [Fact(Timeout = TimeoutMilliseconds)]
    public Task NoConflicts_ThisRepository_IsHealthy()
    {
        // Act
        var result = GitAssert.Open(RepositoryRoot).NoConflicts();

        // Assert
        return CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoConflicts), result);
    }

    // Trigger: An agent working on this repository is handed a merge, rebase, cherry-pick, or revert that stopped, and
    //          leaves it unfinished and not aborted.
    // Behavior: The suite fails, and the failure names the operation, gives the command that finishes it, and says in
    //           words what aborting throws away.
    // Assertion: The shared healthy snapshot: a healthy result with no files. On a failure, the received file holds
    //            the check's whole result.
    [Fact(Timeout = TimeoutMilliseconds)]
    public Task NoOperationInProgress_ThisRepository_IsHealthy()
    {
        // Act
        var result = GitAssert.Open(RepositoryRoot).NoOperationInProgress();

        // Assert
        return CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoOperationInProgress), result);
    }

    // Trigger: An agent working on this repository commits or stages a file that a .gitignore rule, .git/info/exclude,
    //          or the machine's global ignore file matches, such as build output or a snapshot's .received.txt.
    // Behavior: The suite fails, and the failure names the file, or the folder, and the command that untracks it.
    // Assertion: The shared healthy snapshot: a healthy result with no files. On a failure, the received file holds
    //            the check's whole result.
    [Fact(Timeout = TimeoutMilliseconds)]
    public Task NoTrackedIgnoredFiles_ThisRepository_IsHealthy()
    {
        // Act
        var result = GitAssert.Open(RepositoryRoot).NoTrackedIgnoredFiles();

        // Assert
        return CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: An agent working on this repository on Linux adds a file or a folder whose name differs from a
    //          tracked one only in letter case.
    // Behavior: The suite fails, on every system, and the failure names both spellings and how to rename one.
    // Assertion: The shared healthy snapshot: a healthy result with no files. On a failure, the received file holds
    //            the check's whole result.
    [Fact(Timeout = TimeoutMilliseconds)]
    public Task NoNameClashes_ThisRepository_IsHealthy()
    {
        // Act
        var result = GitAssert.Open(RepositoryRoot).NoNameClashes();

        // Assert
        return CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoNameClashes), result);
    }

    // Trigger: An agent working on this repository leaves it in a state that any one of the checks reports.
    // Behavior: The suite fails, and the failure names every broken rule at once, each with its files and fix commands.
    // Assertion: The shared healthy snapshot: six healthy results, no failures, and the message
    //            "All Git checks passed.". On a failure, the received file holds the whole result.
    [Fact(Timeout = TimeoutMilliseconds)]
    public Task RunAll_ThisRepository_IsHealthy()
    {
        // Act
        var result = LoggedGitAssert.RunAll(RepositoryRoot);

        // Assert
        return CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.RunAll), result);
    }
}
