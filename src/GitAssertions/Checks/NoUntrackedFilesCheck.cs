using System.Globalization;

using GitAssertions.Fixes;
using GitAssertions.Messages;
using GitAssertions.WorkingTree;

namespace GitAssertions.Checks;

/// <summary>
/// The NoUntrackedFiles check: fails for every file in the working tree that Git neither tracks nor ignores
/// (<see cref="UntrackedFiles"/>).
/// </summary>
internal static class NoUntrackedFilesCheck
{
    private const string Rule = nameof(GitCheck.NoUntrackedFiles);

    private static readonly IReadOnlyList<FixStep> Fixes =
    [
        FixStep.WithPaths("Fix:", "git add"),

        // The second sentence is always printed, whatever the files are called: the library does not guess which file
        // holds a secret.
        FixStep.TextOnly(
            "Or ignore them: add the paths to .gitignore. " +
            "Do this for any file with a password or a key in it."),

        // Deleting an untracked file cannot be undone, because Git never stored its content. So it is said in words,
        // last, and never given as a command. There is then nothing to paste, and no broader command, such as
        // git clean -fd, to reach for.
        FixStep.TextOnly(
            "Or delete them, if they are not needed. Deleting cannot be undone, " +
            "so an agent may need a person to confirm it."),
    ];

    public static CheckResult Run(RepositoryContents contents)
    {
        var paths = UntrackedFiles.Find(contents);
        if (paths.Length == 0)
        {
            return CheckResult.Healthy(Rule);
        }

        var summary = paths.Length == 1
            ? "1 untracked file found."
            : string.Create(CultureInfo.InvariantCulture, $"{paths.Length} untracked files found.");

        return CheckResult.Failing(Rule, summary, [.. paths.Select(FailureEntry.Path)], Fixes, paths);
    }
}
