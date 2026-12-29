using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// Matches the name of a file on disk to its name in the index as Git does. With <c>core.ignorecase</c>, which Git sets
/// in a repository on Windows and macOS, <c>README.md</c> on disk is the tracked file <c>Readme.md</c>.
/// </summary>
internal sealed class GitPathComparer : IEqualityComparer<GitPath>
{
    /// <summary>Tells names apart by their case, as Git does by default on Linux.</summary>
    public static readonly GitPathComparer ByCase = new(ignoresCase: false);

    private static readonly GitPathComparer IgnoringCase = new(ignoresCase: true);

    private readonly bool _ignoresCase;

    private GitPathComparer(bool ignoresCase)
    {
        _ignoresCase = ignoresCase;
    }

    /// <summary>The comparer that the settings of <paramref name="repository"/> ask for.</summary>
    public static GitPathComparer For(Repository repository)
    {
        return repository.Config.GetValueOrDefault("core.ignorecase", defaultValue: false)
            ? IgnoringCase
            : ByCase;
    }

    /// <summary>Whether the two are one file to Git.</summary>
    public bool Equals(GitPath? x, GitPath? y)
    {
        if (x is null || y is null)
        {
            return ReferenceEquals(x, y);
        }

        return AreSame(x.AsSpan(), y.AsSpan());
    }

    /// <summary>
    /// Whether <paramref name="path"/> is somewhere below <paramref name="folder"/>, or is that folder itself.
    /// </summary>
    /// <param name="path">A file or a folder.</param>
    /// <param name="folder">A path with a slash at its end.</param>
    public bool IsIn(GitPath path, GitPath folder)
    {
        return path.Length >= folder.Length && AreSame(path.AsSpan()[..folder.Length], folder.AsSpan());
    }

    /// <summary>
    /// Where case does not count, the hash ignores the case of every letter: names that are equal here have the same
    /// one, and the few others that share it are told apart by <see cref="Equals(GitPath, GitPath)"/>.
    /// </summary>
    public int GetHashCode(GitPath obj)
    {
        return string.GetHashCode(
            obj.AsSpan(), _ignoresCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }

    /// <summary>
    /// Whether Git reads the two as the same text. When it ignores case, it does so for the letters A to Z only:
    /// <c>été.txt</c> is not the tracked file <c>Été.txt</c>, not even where the file system takes them for one file.
    /// So <see cref="StringComparison.OrdinalIgnoreCase"/> would be wrong here.
    /// </summary>
    private bool AreSame(ReadOnlySpan<char> name, ReadOnlySpan<char> otherName)
    {
        if (!_ignoresCase || name.Length != otherName.Length)
        {
            return name.SequenceEqual(otherName);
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

    private static char ToLower(char letter)
    {
        return char.IsAsciiLetterUpper(letter) ? char.ToLowerInvariant(letter) : letter;
    }
}
