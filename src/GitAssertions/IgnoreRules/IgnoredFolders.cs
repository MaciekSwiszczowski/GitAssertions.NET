using LibGit2Sharp;

namespace GitAssertions.IgnoreRules;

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
    /// <summary>
    /// The folders that were asked about, under their paths: the folder when a rule ignores it, and null when none
    /// does.
    /// </summary>
    private readonly Dictionary<string, GitPath?> _known = new(StringComparer.Ordinal);

    /// <summary>Whether a rule ignores <paramref name="path"/>, by itself or with a folder above it.</summary>
    public bool IsIgnored(GitPath path)
    {
        // Workaround (LibGit2_BringsBackFileInIgnoredFolder): asked about a file, libgit2 lets a "!" rule that matches it
        // win over the ignored folder. Once it does not, the second question is enough. TopmostAbove stays: a finding
        // is the whole ignored folder.
        return TopmostAbove(path) is not null || repository.Ignore.IsPathIgnored(path.Value);
    }

    /// <summary>
    /// The topmost ignored folder above <paramref name="path"/>, with its trailing slash: <c>bin/</c> for
    /// <c>bin/Debug/app.dll</c>. Null when no folder above it is ignored; a rule may still ignore the path itself.
    /// </summary>
    public GitPath? TopmostAbove(GitPath path)
    {
        var known = _known.GetAlternateLookup<ReadOnlySpan<char>>();
        foreach (var folderPath in path.FolderPaths())
        {
            if (!known.TryGetValue(folderPath.Span, out var ignored))
            {
                // The trailing slash tells libgit2 that this is a folder, even when it is gone from the working tree.
                var folder = folderPath.ToString();
                ignored = repository.Ignore.IsPathIgnored(folder) ? new GitPath(folder) : null;
                _known.Add(folder, ignored);
            }

            if (ignored is not null)
            {
                return ignored;
            }
        }

        return null;
    }
}
