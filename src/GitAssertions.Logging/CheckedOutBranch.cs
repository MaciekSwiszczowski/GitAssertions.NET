using System.Diagnostics.CodeAnalysis;

using LibGit2Sharp;

namespace GitAssertions.Logging;

/// <summary>
/// Says for the run log which branch of the repository is checked out. The result of the checks does not name it, so
/// the log reads it itself.
/// </summary>
internal static class CheckedOutBranch
{
    /// <summary>
    /// The name of the branch, such as <c>main</c>, or <c>detached at &lt;sha&gt;</c> when a commit is checked out
    /// without one, as during a rebase. When it cannot be read, <c>unknown: </c> and the error.
    /// </summary>
    [SuppressMessage(
        "Correctness",
        "EPC12:Suspicious exception handling",
        Justification = "The field is one line. An error that also stops the checks is in the entry with its stack.")]
    public static string Read(string repo)
    {
        try
        {
            using var repository = new Repository(repo);
            return repository.Info.IsHeadDetached
                ? $"detached at {repository.Head.Tip.Sha}"
                : repository.Head.FriendlyName;
        }
        catch (Exception exception)
        {
            // Every exception, because the branch is only a field of the log: nothing here may fail the test.
            return $"unknown: {exception.GetType().Name}: {exception.Message}";
        }
    }
}
