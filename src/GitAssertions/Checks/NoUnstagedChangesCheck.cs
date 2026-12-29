using System.Globalization;

using GitAssertions.Findings;
using GitAssertions.Fixes;
using GitAssertions.WorkingTree;

using LibGit2Sharp;

namespace GitAssertions.Checks;

/// <summary>
/// The NoUnstagedChanges check: fails for every tracked file whose working-tree copy differs from the index, edited or
/// deleted. The failure message puts the kind of change in front of each file it lists, such as
/// <c>modified: readme.txt</c>. A sentence in it says that the changes can be discarded.
/// <para>
/// A file recorded with <c>git add -N</c> (intent to add) has a kind of its own, and when it is the only kind, that
/// sentence is left out: Git holds the file with no content, so discarding its change would empty it.
/// </para>
/// <para>
/// A conflict is left to <see cref="NoConflictsCheck"/>. Known gap, not fixed: <c>git status</c> also lists a file that
/// was replaced by one of another type, such as a symbolic link, and no check does.
/// </para>
/// </summary>
internal static class NoUnstagedChangesCheck
{
    private const string Rule = nameof(GitCheck.NoUnstagedChanges);

    private static readonly IReadOnlyList<FixStep> Fixes =
    [
        FixStep.WithPaths("Fix:", "git add"),

        // Discarding edits cannot be undone, because Git never stored them. So it is said in words, last, and never
        // given as a command. It is left out when every finding is an intent-to-add file: the index holds such a file
        // with no content, so discarding would empty it, and it would stay unstaged.
        FixStep.TextOnly(
            "Or discard the changes, if they are not needed. Discarding cannot be undone, " +
            "so an agent may need a person to confirm it.",
            static finding => finding.Kind != FindingKind.IntentToAdd),
    ];

    public static CheckResult Run(RepositoryContents contents)
    {
        Finding[] findings =
        [
            .. contents.Walk.Modified.Select(path => ToFinding(contents.Repository, path)),
            .. contents.Walk.Deleted.Select(static path => Finding.Change(FindingKind.Deleted, path)),
        ];

        if (findings.Length == 0)
        {
            return CheckResult.Healthy(Rule);
        }

        var summary = findings.Length == 1
            ? "1 file has unstaged changes."
            : string.Create(CultureInfo.InvariantCulture, $"{findings.Length} files have unstaged changes.");

        return CheckResult.Failing(
            Rule, summary, findings, Fixes, findings.Select(static finding => finding.Path));
    }

    private static Finding ToFinding(Repository repository, GitPath modified)
    {
        var kind = IntentToAdd.IsRecordedFor(repository, modified) ? FindingKind.IntentToAdd : FindingKind.Modified;
        return Finding.Change(kind, modified);
    }
}
