using System.Text.Json;

namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// What the <c>.gitignore</c> files of the <see cref="IgnoreRulesTree"/> hold in one try of a random test.
/// <see cref="RandomIgnoreRules"/> and <see cref="IgnoreRuleSetGenerator"/> make such sets.
/// </summary>
internal sealed class IgnoreRuleSet
{
    /// <summary>The content of each file, by its path.</summary>
    private readonly Dictionary<string, string> _files;

    /// <param name="contentIn">
    /// The content of the <c>.gitignore</c> in a folder. It is called once for each of
    /// <see cref="IgnoreRulesTree.FoldersWithRules"/>, with the folder, such as <c>src/</c>.
    /// </param>
    public IgnoreRuleSet(Func<string, string> contentIn)
    {
        _files = IgnoreRulesTree.FoldersWithRules.ToDictionary(static folder => $"{folder}.gitignore", contentIn);
    }

    /// <summary>Writes all the files, the empty ones too, so that no rule of the set before this one stays.</summary>
    public void WriteTo(TempRepo repo)
    {
        foreach (var (path, content) in _files)
        {
            repo.AddFile(path, content);
        }
    }

    /// <summary>
    /// The files that are not empty, for the message of a failed test. It is JSON because that shows what decides here
    /// and is easy to miss: a tab, a CRLF, or a backslash at the end of a rule.
    /// </summary>
    public override string ToString()
    {
        return JsonSerializer.Serialize(_files.Where(static file => file.Value.Length > 0).ToDictionary());
    }
}
