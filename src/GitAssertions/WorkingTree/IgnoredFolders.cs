using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// Tells which folders of an open repository are ignored. In Git an ignored folder decides for everything in it, and
/// no <c>!</c> rule, which takes a path back from an earlier rule, brings a file in it back. libgit2, which reads the
/// rules for the checks, asks about the file first. So there a <c>!</c> rule that matches the file wins, and a check
/// has to ask about the folders above it too.
/// </summary>
/// <remarks>
/// Each folder is asked about once, not once per file in it: a build folder can hold thousands. So one instance is
/// good for one set of rules: after a change to the rules in memory, make a new one.
/// </remarks>
internal sealed class IgnoredFolders(Repository repository)
{
    private readonly Dictionary<string, bool> _known = new(StringComparer.Ordinal);

    /// <summary>Whether a rule ignores <paramref name="path"/>, by itself or with a folder above it.</summary>
    public bool IsIgnored(string path)
    {
        return TopmostAbove(path) is not null || repository.Ignore.IsPathIgnored(path);
    }

    /// <summary>
    /// The topmost ignored folder above <paramref name="path"/>, with its trailing slash: <c>bin/</c> for
    /// <c>bin/Debug/app.dll</c>. Null when no folder above it is ignored; a rule may still ignore the path itself.
    /// </summary>
    public string? TopmostAbove(string path)
    {
        for (var slash = path.IndexOf('/', StringComparison.Ordinal);
             slash >= 0;
             slash = path.IndexOf('/', slash + 1))
        {
            // The trailing slash tells libgit2 that this is a folder, even when it is gone from the working tree.
            var folder = path[..(slash + 1)];
            if (!_known.TryGetValue(folder, out var isIgnored))
            {
                isIgnored = repository.Ignore.IsPathIgnored(folder);
                _known[folder] = isIgnored;
            }

            if (isIgnored)
            {
                return folder;
            }
        }

        return null;
    }
}
