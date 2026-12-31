using GitAssertions.Fixes;

using LibGit2Sharp;

namespace GitAssertions.Checks;

/// <summary>
/// The NoOperationInProgress check: fails while a merge, rebase, cherry-pick, or revert is stopped halfway, or while a
/// bisect is left open. <c>git status</c> then says, for example, "You have unmerged paths", "rebase in progress", or
/// "You are currently bisecting".
/// <para>
/// The check reads what libgit2 reports as the current operation. Git keeps that in state files, such as
/// <c>MERGE_HEAD</c> and <c>rebase-merge/</c>, until the operation is finished or aborted. Those of a bisect stay until
/// <c>git bisect reset</c>, even after it has found the first bad commit.
/// </para>
/// <list type="bullet">
/// <item>An operation can stop without a conflict: a merge before its commit (<c>git merge --no-commit</c>), and a
/// rebase at an <c>edit</c> step or after a failing <c>--exec</c> command. libgit2 reports the same operation with a
/// conflict and without one, so the message says "Fix: once any conflicts are resolved".</item>
/// <item>The failure lists no file, because the operation belongs to the repository, not to a path.</item>
/// <item>Known gap, not fixed: a cherry-pick or revert of several commits passes when it stopped on a conflict and went
/// on with <c>git commit</c> or <c>git reset --hard</c> instead of <c>--continue</c>. The commits that were never
/// applied are still in <c>sequencer/todo</c>, and <c>git status</c> names the operation, but libgit2 reports
/// none.</item>
/// </list>
/// </summary>
internal static class NoOperationInProgressCheck
{
    private const string Rule = nameof(GitCheck.NoOperationInProgress);

    public static CheckResult Run(Repository repository)
    {
        var operation = repository.Info.CurrentOperation;

        if (operation == CurrentOperation.None)
        {
            return CheckResult.Healthy(Rule);
        }

        if (operation == CurrentOperation.Bisect)
        {
            // A bisect has no --continue and no --abort, and it is not stopped on a conflict: git bisect reset ends it.
            return CheckResult.Failing(
                Rule,
                "a bisect is in progress.",
                findings: [],
                [FixStep.WithCommand("Fix: to end it and return to where you started, run:", "git bisect reset")],
                files: []);
        }

        var command = CommandOf(operation);
        if (command is null)
        {
            // An operation with no command of its own yet (git am): libgit2's name for it, and a pointer to git
            // status, which says how to finish or abort that one.
            return CheckResult.Failing(
                Rule,
                $"a Git operation ({operation}) is in progress.",
                findings: [],
                [FixStep.TextOnly("Fix: run \"git status\" to see how to finish or abort it.")],
                files: []);
        }

        return CheckResult.Failing(
            Rule,
            $"a {command} is in progress.",
            findings: [],
            [
                // git opens an editor for the commit message, and an agent has no terminal to close it in. The editor
                // "true" does nothing and ends at once, so git keeps the message it has prepared.
                FixStep.WithCommand(
                    "Fix: once any conflicts are resolved and staged, run:",
                    $"git -c core.editor=true {command} --continue"),
                // In words only: aborting makes the check pass at once, so an agent would paste a command for it, and
                // the work done so far would be gone.
                FixStep.TextOnly(
                    "Or abort it, if it is not wanted. Aborting throws away the conflict resolutions made so far, " +
                    "so an agent may need a person to confirm it."),
            ],
            files: []);
    }

    /// <summary>
    /// The Git command that started the operation, which also finishes it with <c>--continue</c> or gives it up with
    /// <c>--abort</c>; null for an operation with no mapping yet. libgit2 tells more operations apart than there are
    /// commands, and the same <c>--continue</c> and <c>--abort</c> serve them all:
    /// <list type="bullet">
    /// <item>a rebase, by how it was started;</item>
    /// <item>a cherry-pick or revert of several commits from one of a single commit, because it finds Git's
    /// <c>sequencer/</c> folder beside <c>CHERRY_PICK_HEAD</c> or <c>REVERT_HEAD</c>.</item>
    /// </list>
    /// </summary>
    private static string? CommandOf(CurrentOperation operation)
    {
        return operation switch
        {
            CurrentOperation.Merge => "merge",
            CurrentOperation.Rebase or CurrentOperation.RebaseInteractive or CurrentOperation.RebaseMerge => "rebase",
            CurrentOperation.CherryPick or CurrentOperation.CherryPickSequence => "cherry-pick",
            CurrentOperation.Revert or CurrentOperation.RevertSequence => "revert",
            _ => null,
        };
    }
}
