using System.Globalization;

using GitAssertions.Findings;
using GitAssertions.Fixes;
using GitAssertions.WorkingTree;

namespace GitAssertions.Checks;

/// <summary>
/// The NoNameClashes check: fails for names in the index that differ only in letter case, such as <c>Notes.txt</c> and
/// <c>notes.txt</c> (<see cref="TrackedNames.FindClashes"/>). On Linux nothing seems wrong with them. On Windows one
/// of the files is missing, and Git shows a change that nobody made. The check reads only the index, so the developer
/// on Linux who adds such a name sees the failure too.
/// </summary>
internal static class NoNameClashesCheck
{
    private const string Rule = nameof(GitCheck.NoNameClashes);

    public static CheckResult Run(RepositoryContents contents)
    {
        if (!TrackedNames.HaveClash(contents.TrackedPaths))
        {
            return CheckResult.Healthy(Rule);
        }

        var names = new TrackedNames(contents.TrackedPaths);
        var clashes = names.FindClashes().ToDictionary(static clash => Finding.Names(clash.Names));

        var summary = clashes.Count == 1
            ? "1 name is tracked in more than one letter case."
            : string.Create(
                CultureInfo.InvariantCulture,
                $"{clashes.Count} names are tracked in more than one letter case.");

        return CheckResult.Failing(
            Rule,
            summary,
            [.. clashes.Keys],
            NoNameClashesFixes.For(clashes, names),
            [.. clashes.Values.SelectMany(static clash => clash.Names)]);
    }
}
