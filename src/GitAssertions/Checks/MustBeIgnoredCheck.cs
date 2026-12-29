using System.Globalization;

using GitAssertions.Findings;
using GitAssertions.Fixes;
using GitAssertions.IgnoreRules;
using GitAssertions.WorkingTree;

namespace GitAssertions.Checks;

/// <summary>
/// The MustBeIgnored check: fails for every path of <see cref="RunAllOptions.MustBeIgnored"/> that Git does not ignore.
/// It asks what the rules say now, and does not look for the edit that changed them. So it goes on failing after the
/// edit is committed, and a rule written in another way passes.
/// </summary>
internal static class MustBeIgnoredCheck
{
    private const string Rule = nameof(RunAllOptions.MustBeIgnored);

    /// <summary>
    /// Stands for any file in a folder. For the folder itself, libgit2 and Git disagree when the rules are
    /// <c>secrets/*</c> and <c>!secrets/readme.md</c>.
    /// </summary>
    private const string AnyFile = "gitassertions-any-file";

    // No line suggests taking a path out of the option: an agent told to make the tests pass would do that first.
    private static readonly IReadOnlyList<FixStep> Fixes =
    [
        FixStep.TextOnly(
            "Fix: ignore them again in .gitignore. " +
            "Either a rule is missing there, or a ! rule brings them back."),

        // When the files are on disk, NoUntrackedFiles fails too, and offers git add for them.
        FixStep.TextOnly("Do not add their files to Git, even if another message offers git add."),
    ];

    public static CheckResult Run(RepositoryContents contents, IEnumerable<GitPath> paths)
    {
        contents.DroppedIgnoreRules.GiveBack(contents.Repository);
        var ignoredFolders = new IgnoredFolders(contents.Repository);
        GitPath[] notIgnored =
        [
            .. paths.Where(path =>
                !ignoredFolders.IsIgnored(path.IsFolder ? new GitPath(path.Value + AnyFile) : path)),
        ];
        if (notIgnored.Length == 0)
        {
            return CheckResult.Healthy(Rule);
        }

        var summary = notIgnored.Length == 1
            ? "1 path is not ignored."
            : string.Create(CultureInfo.InvariantCulture, $"{notIgnored.Length} paths are not ignored.");

        return CheckResult.Failing(Rule, summary, [.. notIgnored.Select(Finding.Of)], Fixes, notIgnored);
    }
}
