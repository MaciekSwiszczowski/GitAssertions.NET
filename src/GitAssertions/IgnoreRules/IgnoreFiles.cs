using System.Text;

namespace GitAssertions.IgnoreRules;

/// <summary>
/// Reads the files that hold ignore rules, such as <c>.gitignore</c>, each at most once. Two classes need their rules:
/// <see cref="DroppedIgnoreRules"/> to repair how libgit2 reads them, and <see cref="PossibleIgnoreRules"/> to find the
/// tracked files that a rule may match.
/// </summary>
/// <remarks>
/// An instance belongs to one call on <see cref="GitAssert"/>, so a change to a file is seen by the next call.
/// </remarks>
/// <param name="workingFolder">The root of the working tree, as a path on disk.</param>
internal sealed class IgnoreFiles(string workingFolder)
{
    /// <summary>The name of the file with the rules for the folder it is in, and for the folders below.</summary>
    public const string FileName = ".gitignore";

    private readonly Dictionary<string, IReadOnlyList<IgnoreRule>> _known = new(StringComparer.Ordinal);

    /// <summary>The rules of the <c>.gitignore</c> in <paramref name="folder"/>, in their order.</summary>
    public IReadOnlyList<IgnoreRule> RulesOf(GitPath folder)
    {
        return RulesIn(folder.Value + FileName);
    }

    /// <summary>
    /// The rules in <paramref name="file"/>, in their order. None when it cannot be read, such as one deleted from the
    /// working tree: Git and libgit2 take no rule from it either, and go on.
    /// </summary>
    /// <param name="file">A path on disk. One that is not absolute starts at the root of the working tree.</param>
    public IReadOnlyList<IgnoreRule> RulesIn(string file)
    {
        if (!_known.TryGetValue(file, out var rules))
        {
            rules = Read(Path.Combine(workingFolder, file));
            _known.Add(file, rules);
        }

        return rules;
    }

    private static List<IgnoreRule> Read(string file)
    {
        List<IgnoreRule> rules = [];
        if (!File.Exists(file))
        {
            return rules;
        }

        try
        {
            // Not File.ReadLines, which recognizes UTF-16, and would find rules where Git finds none.
            var text = Encoding.UTF8.GetString(File.ReadAllBytes(file)).AsSpan().TrimStart('\uFEFF');

            // Not EnumerateLines, which ends a line at a form feed too, among others. Git ends it at a line feed only.
            foreach (var range in text.Split(LineBreak.Lf))
            {
                var line = text[range];
                var hasCr = line.EndsWith(LineBreak.Cr, StringComparison.Ordinal);
                if (IgnoreRule.Parse(hasCr ? line[..^1] : line) is { } rule)
                {
                    rules.Add(rule);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The list is still empty: only reading the file throws.
        }

        return rules;
    }
}
