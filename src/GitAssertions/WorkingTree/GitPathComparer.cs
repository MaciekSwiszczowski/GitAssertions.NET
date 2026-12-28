using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// Matches the name of a file on disk to its name in the index as Git does. With <c>core.ignorecase</c>, which Git sets
/// in a repository on Windows and macOS, <c>README.md</c> on disk is the tracked file <c>Readme.md</c>.
/// </summary>
/// <remarks>
/// Git ignores the case of the letters A to Z only: <c>été.txt</c> is not the tracked file <c>Été.txt</c>, not even
/// where the file system takes them for one file. So <see cref="StringComparer.OrdinalIgnoreCase"/>, which ignores the
/// case of every letter, would hide a file that <c>git status</c> lists.
/// </remarks>
internal sealed class GitPathComparer : IEqualityComparer<string>
{
    private static readonly GitPathComparer IgnoringCase = new();

    private GitPathComparer()
    {
    }

    /// <summary>The comparer that the settings of <paramref name="repository"/> ask for.</summary>
    public static IEqualityComparer<string> For(Repository repository)
    {
        return repository.Config.GetValueOrDefault("core.ignorecase", defaultValue: false)
            ? IgnoringCase
            : StringComparer.Ordinal;
    }

    public bool Equals(string? x, string? y)
    {
        if (x is null || y is null || x.Length != y.Length)
        {
            return ReferenceEquals(x, y);
        }

        for (var index = 0; index < x.Length; index++)
        {
            if (x[index] != y[index] && ToLower(x[index]) != ToLower(y[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// The hash that ignores the case of every letter: names that are equal here have the same one, and the few others
    /// that share it are told apart by <see cref="Equals(string?, string?)"/>.
    /// </summary>
    public int GetHashCode(string obj)
    {
        return StringComparer.OrdinalIgnoreCase.GetHashCode(obj);
    }

    private static char ToLower(char letter)
    {
        return char.IsAsciiLetterUpper(letter) ? char.ToLowerInvariant(letter) : letter;
    }
}
