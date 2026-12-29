using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// Matches the name of a file on disk to its name in the index as Git does. With <c>core.ignorecase</c>, which Git sets
/// in a repository on Windows and macOS, <c>README.md</c> on disk is the tracked file <c>Readme.md</c>.
/// </summary>
internal sealed class GitPathComparer : IEqualityComparer<GitPath>
{
    private static readonly GitPathComparer IgnoringCase = new();

    private GitPathComparer()
    {
    }

    /// <summary>The comparer that the settings of <paramref name="repository"/> ask for.</summary>
    public static IEqualityComparer<GitPath> For(Repository repository)
    {
        return repository.Config.GetValueOrDefault("core.ignorecase", defaultValue: false)
            ? IgnoringCase
            : EqualityComparer<GitPath>.Default;
    }

    /// <summary>
    /// Whether the two are one file to Git, which ignores the case of the letters A to Z only: <c>été.txt</c> is not
    /// the tracked file <c>Été.txt</c>, not even where the file system takes them for one file.
    /// </summary>
    /// <remarks>
    /// No method of .NET compares this way:
    /// <list type="bullet">
    /// <item>
    /// <see cref="StringComparer.OrdinalIgnoreCase"/> ignores the case of every letter, so it would hide a file that
    /// <c>git status</c> lists.
    /// </item>
    /// <item>
    /// <c>Ascii.EqualsIgnoreCase</c> finds any two names with a letter such as <c>é</c> different, even <c>été.txt</c>
    /// and <c>été.txt</c>, so a tracked file would be reported as untracked.
    /// </item>
    /// </list>
    /// </remarks>
    public bool Equals(GitPath x, GitPath y)
    {
        var (name, otherName) = (x.Value, y.Value);
        if (name.Length != otherName.Length)
        {
            return false;
        }

        for (var index = 0; index < name.Length; index++)
        {
            if (name[index] != otherName[index] && ToLower(name[index]) != ToLower(otherName[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// The hash that ignores the case of every letter: names that are equal here have the same one, and the few others
    /// that share it are told apart by <see cref="Equals(GitPath, GitPath)"/>.
    /// </summary>
    public int GetHashCode(GitPath obj)
    {
        return StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Value);
    }

    private static char ToLower(char letter)
    {
        return char.IsAsciiLetterUpper(letter) ? char.ToLowerInvariant(letter) : letter;
    }
}
