using System.Diagnostics.CodeAnalysis;

using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// Opens the repository for one call on <see cref="GitAssert"/> and closes it again. LibGit2Sharp, the library that
/// reads it, reports errors with exceptions of its own; none of them gets past this class.
/// </summary>
internal static class RepositoryReader
{
    /// <summary>
    /// Opens the repository, runs <paramref name="read"/> on it, and closes it before returning. Every check, and
    /// <see cref="GitAssert.RunAll()"/>, reads through here, so no handle outlives a call.
    /// <list type="bullet">
    /// <item><paramref name="read"/> must return finished data, such as a list or a count, never a lazy query over the
    /// repository: the repository is closed by the time the caller looks at the result.</item>
    /// <item>Do not keep the repository open in a field of <see cref="GitAssert"/> instead. Parallel tests may share
    /// one instance, and when one of them closed the repository while another was reading, the whole test process
    /// crashed: libgit2 is native code, so that is an access violation and not an exception.</item>
    /// </list>
    /// </summary>
    public static T Read<T>(string repoPath, Func<Repository, T> read)
    {
        return WithoutLibGit2SharpExceptions(() =>
        {
            using var repository = new Repository(repoPath);
            return read(repository);
        });
    }

    /// <summary>
    /// Whether the repository in the folder is a bare one, or null when the folder holds no repository. One opening of
    /// the repository answers both questions, so <see cref="GitAssert.Open"/> does not ask
    /// <see cref="Repository.IsValid"/> first, which opens it too.
    /// </summary>
    public static bool? IsBare(string repoPath)
    {
        return WithoutLibGit2SharpExceptions<bool?>(() =>
        {
            try
            {
                using var repository = new Repository(repoPath);
                return repository.Info.IsBare;
            }
            // Stryker disable once Block: without the return, the answer is null too.
            catch (RepositoryNotFoundException)
            {
                return null;
            }
        });
    }

    /// <summary>
    /// Runs <paramref name="call"/> and re-throws any LibGit2Sharp exception as an
    /// <see cref="InvalidOperationException"/> that carries only its message. LibGit2Sharp is an implementation detail:
    /// its exception types must not reach the caller, not even as an inner exception, which is why the original is
    /// not attached. Every LibGit2Sharp call goes through here.
    /// </summary>
    [SuppressMessage(
        "Design",
        "MA0054:Embed the caught exception as innerException",
        Justification = "The inner exception would hand a LibGit2Sharp type to the caller; only its message is kept.")]
    private static T WithoutLibGit2SharpExceptions<T>(Func<T> call)
    {
        try
        {
            return call();
        }
        catch (LibGit2SharpException exception)
        {
            throw new InvalidOperationException(exception.Message);
        }
    }
}
