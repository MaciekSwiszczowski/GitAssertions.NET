using System.Globalization;

using LibGit2Sharp;

namespace GitAssertions;

/// <summary>
/// The NoUntrackedFiles check: fails for every file in the working tree that Git neither tracks nor ignores. Where
/// libgit2 reads <c>!</c> rules differently from Git, the check makes up for it: <see cref="DroppedIgnoreRules"/>
/// before it reads the status, and <see cref="IgnoredFolders"/> on what the status reports.
/// </summary>
internal static class NoUntrackedFilesCheck
{
    private const string Rule = "NoUntrackedFiles";

    private static readonly IReadOnlyList<FixStep> Fixes =
    [
        FixStep.WithPaths("Fix:", "git add"),
        FixStep.TextOnly("Or ignore them: add the paths to .gitignore."),

        // Deleting an untracked file cannot be undone, because Git never stored its content. So it is said in words,
        // last, and never given as a command. There is then nothing to paste, and no broader command, such as
        // git clean -fd, to reach for.
        FixStep.TextOnly(
            "Or delete them, if they are not needed. Deleting cannot be undone, " +
            "so an agent may need a person to confirm it."),
    ];

    public static CheckResult Run(Repository repository)
    {
        DroppedIgnoreRules.GiveBack(repository, repository.Index.Select(static entry => entry.Path));
        var ignoredFolders = new IgnoredFolders(repository);

        string[] paths =
        [
            .. repository.RetrieveStatus(CreateStatusOptions())
                .Where(static entry => entry.State.HasFlag(FileStatus.NewInWorkdir))
                .Select(static entry => entry.FilePath)

                // libgit2 walks into an ignored folder that holds a tracked file, and lists what a "!" rule matches
                // there. In Git the ignored folder decides, so those files are left out.
                .Where(path => ignoredFolders.TopmostAbove(path) is null),
        ];

        if (paths.Length == 0)
        {
            return CheckResult.Healthy(Rule);
        }

        var summary = paths.Length == 1
            ? "1 untracked file found."
            : string.Create(CultureInfo.InvariantCulture, $"{paths.Length} untracked files found.");

        return CheckResult.Failing(Rule, summary, [.. paths.Select(FailureEntry.Path)], Fixes, paths);
    }

    /// <summary>
    /// A new instance per read: <see cref="StatusOptions"/> is mutable, and one <see cref="GitAssert"/> may be shared
    /// by tests that run in parallel, so no two reads may use the same instance.
    /// </summary>
    private static StatusOptions CreateStatusOptions()
    {
        return new StatusOptions
        {
            // An untracked file shows when the working tree is compared with the index. Comparing HEAD with the index
            // is not needed.
            Show = StatusShowOption.WorkDirOnly,
            IncludeUntracked = true,

            // Without this, a new folder is reported as "tmp/", not as the files in it, and the fix commands would
            // name a folder.
            RecurseUntrackedDirs = true,

            // Not needed for the result: an ignored file reads Ignored, never NewInWorkdir, so the filter drops it
            // either way. Off, libgit2 does not list ignored files at all, such as every file under bin/ and obj/.
            IncludeIgnored = false,

            // git status lists a file moved without git mv as a deleted path plus an untracked one. With rename
            // detection on, libgit2 would pair the two, and the new path would no longer read as untracked.
            DetectRenamesInWorkDir = false,
        };
    }
}
