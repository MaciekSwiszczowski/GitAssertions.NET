using GitAssertions.Findings;

namespace GitAssertions.Fixes;

/// <summary>
/// The advice in the message of a failing <see cref="GitAssert.NoTrackedIgnoredFiles"/>, which found files that Git
/// tracks although an ignore rule matches them. The reader of the message, a person or an agent, follows it; the library
/// changes nothing. The advice depends on whether a finding, which is one file or one folder, is committed:
/// <list type="bullet">
/// <item>Only staged, such as <c>.env</c> after <c>git add -f</c>: nobody else has the file, so the message offers the
/// command that stops tracking it.</item>
/// <item>Committed: that command would delete the file from everyone else's disk at their next pull. And often the rule
/// is wrong and not the file, such as <c>[Dd]ebug/</c> for a source folder <c>src/Debug/</c>. So the message shows how
/// to find the rule and how to keep the file, and says only in words how to stop tracking it.</item>
/// </list>
/// </summary>
internal static class NoTrackedIgnoredFilesFixes
{
    /// <summary>
    /// The blocks of the message after the list of what was found: first for the staged findings, then for the
    /// committed ones.
    /// </summary>
    /// <param name="committed">
    /// The findings that are committed. Every other finding of the check is only staged.
    /// </param>
    public static IReadOnlyList<FixStep> For(IReadOnlySet<Finding> committed)
    {
        return
        [
            FixStep.WithPaths(
                "Fix (the files stay on disk), then commit:",
                "git rm -r --cached",
                finding => !committed.Contains(finding)),

            // --no-index, because git check-ignore otherwise says nothing about a tracked file.
            FixStep.WithPaths(
                "See which rule matches:",
                "git check-ignore -v --no-index",
                committed.Contains),
            FixStep.TextOnly(KeepSentence(committed), committed.Contains),
            FixStep.TextOnly(
                committed.Count == 1
                    ? "Or stop tracking it with git rm --cached, then commit. The next pull deletes it from everyone " +
                      "else's disk, so an agent may need a person to confirm it."
                    : "Or stop tracking them with git rm --cached, then commit. The next pull deletes them from " +
                      "everyone else's disk, so an agent may need a person to confirm it.",
                committed.Contains),
        ];
    }

    /// <summary>
    /// How to keep a committed file: with a <c>!</c> rule, which brings back what an earlier rule ignores. The sentence
    /// writes the rule out for one finding, and for several it gives the first as an example, so that the reader
    /// decides about each. Only a shell-safe path is written as a rule: it is safe to print, and it holds none of the
    /// characters that mean something else in a .gitignore, such as <c>*</c> and <c>[</c>.
    /// </summary>
    private static string KeepSentence(IReadOnlySet<Finding> committed)
    {
        var path = committed.Select(static finding => finding.Path)
            .Where(CommandPath.IsShellSafe)
            .Order(GitPath.Ordinal)
            .Select(static path => path.Value)
            .FirstOrDefault();

        if (committed.Count == 1 && path is not null)
        {
            return $"If it belongs in the repository, keep it: add !/{path} to .gitignore, below that rule.";
        }

        var subject = committed.Count == 1 ? "it" : "any of them";
        var example = path is null ? "" : $" such as !/{path},";
        return $"If {subject} belongs in the repository, keep it: add a ! rule for it to .gitignore,{example} " +
               "below the rule that matches it.";
    }
}
