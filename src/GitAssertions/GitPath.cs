namespace GitAssertions;

/// <summary>
/// The path of a file or a folder as Git writes it: from the root of the repository, with <c>/</c> between the names on
/// every system, such as <c>src/a.cs</c>. A folder ends with a slash, <c>bin/</c>, and the root itself is empty.
/// <para>
/// A path on disk, such as the one <see cref="GitAssert.Open"/> takes, stays a plain string. So do the paths in the
/// public types, such as <see cref="CheckResult.Files"/>, which are converted when they come in or go out. There is no
/// implicit conversion, because with one the compiler would accept any string as a path.
/// </para>
/// </summary>
/// <remarks>
/// A class and not a struct, although it only wraps a string. .NET ships its collections and LINQ compiled for classes,
/// but for a struct of ours the JIT has to compile them again in every process. That made the first
/// <see cref="GitAssert.RunAll()"/> of a test run about 20 ms slower.
/// </remarks>
internal sealed record GitPath(string Value)
{
    /// <summary>Sorts by character code, so the order is the same on every machine, whatever its culture.</summary>
    public static readonly IComparer<GitPath> Ordinal =
        Comparer<GitPath>.Create(static (path, other) => string.CompareOrdinal(path.Value, other.Value));

    /// <summary>The number of characters, with the slash of a folder.</summary>
    public int Length => Value.Length;

    /// <summary>
    /// Whether it is written as a folder, with a slash at the end. The index writes a submodule without one.
    /// </summary>
    public bool IsFolder => AsSpan().EndsWith('/');

    /// <summary>
    /// The folder that holds the file or the folder: <c>src/</c> for <c>src/a.cs</c> and for <c>src/lib/</c>. For a
    /// name in the root it is the root, which is empty.
    /// </summary>
    public GitPath Parent => new(Value[..(AsSpan()[..^(IsFolder ? 1 : 0)].LastIndexOf('/') + 1)]);

    /// <summary>
    /// The path without the slash that marks a folder, to compare the name of a folder with that of a file, or for a
    /// command that takes the bare name.
    /// </summary>
    public GitPath WithoutSlash => IsFolder ? new GitPath(Value[..^1]) : this;

    /// <summary>
    /// The paths of the folders on the way down to the path, the topmost first: <c>bin/</c> and <c>bin/Debug/</c> for
    /// <c>bin/Debug/app.dll</c>. For a folder, the last one is the folder itself. Each is a part of
    /// <see cref="Value"/> and not a copy, because a caller mostly looks up a folder that it knows already.
    /// </summary>
    public IEnumerable<ReadOnlyMemory<char>> FolderPaths()
    {
        for (var index = 0; index < Value.Length; index++)
        {
            if (Value[index] == '/')
            {
                yield return Value.AsMemory(0, index + 1);
            }
        }
    }

    /// <summary>The characters of the path, to look at them without a copy.</summary>
    public ReadOnlySpan<char> AsSpan()
    {
        return Value.AsSpan();
    }

    public override string ToString()
    {
        return Value;
    }
}
