using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests.Checks;

/// <summary>
/// Pins <see cref="GitAssert.NoOperationInProgress"/> against real repositories. A merge, rebase, cherry-pick, or
/// revert that stopped, on a conflict or without one, fails the check until someone finishes or aborts it. The message
/// names the operation and its own <c>--continue</c> and <c>--abort</c> commands.
/// </summary>
/// <remarks>
/// LibGit2Sharp sets up every operation here, and leaves it in progress as Git does. Each stops on a conflict, except a
/// merge that stops before its commit (<c>git merge --no-commit</c>).
/// <para>
/// What LibGit2Sharp cannot set up is built with real Git, by these scripts of <see cref="Scripts.ScriptTests"/>:
/// </para>
/// <list type="bullet">
/// <item><c>Cherry_pick_sequence_conflict</c> and <c>Revert_sequence_conflict</c>: several commits in one command,
/// because libgit2 has no sequencer.</item>
/// <item><c>Rebase_exec_fails</c>: a rebase that stopped without a conflict, because libgit2 has no interactive
/// rebase.</item>
/// <item><c>Bisect_in_progress</c>: a bisect, whose message is its own and names <c>git bisect reset</c>.</item>
/// <item><c>Am_conflict</c>: a <c>git am</c> stopped on a conflict, which gets the generic message.</item>
/// <item><c>Merge_conflict_aborted</c>: a merge aborted with <c>git merge --abort</c>, which passes.</item>
/// </list>
/// <para>
/// Do not write Git's state files by hand to fake an operation: the test would then pin a guess of what Git writes.
/// </para>
/// <para>
/// Every test ends in a snapshot (<see cref="CheckResultSnapshot"/>) and asserts nothing else. The healthy scenarios
/// share NoOperationInProgress.IsHealthy.verified.txt.
/// </para>
/// </remarks>
public sealed class NoOperationInProgressTests
{
    private const string Feature = "feature";

    // Trigger: An agent finishes its work in a repository where no operation stopped halfway.
    // Behavior: The check passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files and the message
    //            "NoOperationInProgress: OK.".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoOperationInProgress_CleanRepository_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoOperationInProgress());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoOperationInProgress), result);
    }

    // Trigger: An agent works in a repository created with git init, before anything was committed.
    // Behavior: A repository with no commits has no operation in progress, and the check passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files and the message
    //            "NoOperationInProgress: OK.".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoOperationInProgress_RepositoryWithNoCommits_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoOperationInProgress());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoOperationInProgress), result);
    }

    // Trigger: A feature branch and main both change the same line of readme.txt, and merging the feature branch stops
    //          on the conflict; nobody finishes or aborts the merge.
    // Behavior: The check fails, names the merge, and offers git merge --continue once the conflicts are resolved and
    //           staged, or git merge --abort.
    // Assertion: The snapshot's message is the spec's NoOperationInProgress example character for character, and Files
    //            is empty.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoOperationInProgress_MergeLeftOpenOnConflict_PrintsSpecExample()
    {
        // Arrange
        using var repo = TempRepo.Create();
        DivergeOnInitialFile(repo).Merge(Feature);

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoOperationInProgress());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A feature branch and main both change the same line of readme.txt, and rebasing the feature branch onto
    //          main stops on the conflict; nobody finishes or aborts the rebase.
    // Behavior: The check fails and names the rebase, although libgit2 calls this state RebaseMerge; the commands are
    //           git rebase --continue and git rebase --abort.
    // Assertion: The snapshot's message names "a rebase" and both rebase commands, and Files is empty.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoOperationInProgress_RebaseLeftOpenOnConflict_FailsAsRebase()
    {
        // Arrange
        using var repo = TempRepo.Create();
        DivergeOnInitialFile(repo).Checkout(Feature).Rebase(TempRepo.MainBranch);

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoOperationInProgress());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A feature branch and main both change the same line of readme.txt, and cherry-picking the feature
    //          branch's commit onto main stops on the conflict; nobody finishes or aborts the cherry-pick.
    // Behavior: The check fails and names the cherry-pick, with git cherry-pick --continue and git cherry-pick --abort.
    // Assertion: The snapshot's message names "a cherry-pick" and both cherry-pick commands, and Files is empty.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoOperationInProgress_CherryPickLeftOpenOnConflict_FailsAsCherryPick()
    {
        // Arrange
        using var repo = TempRepo.Create();
        DivergeOnInitialFile(repo).CherryPick(Feature);

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoOperationInProgress());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: An agent reverts a commit that edited a line of readme.txt which a later commit edited again, and the
    //          revert stops on the conflict; nobody finishes or aborts it.
    // Behavior: The check fails and names the revert, with git revert --continue and git revert --abort.
    // Assertion: The snapshot's message names "a revert" and both revert commands, and Files is empty.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoOperationInProgress_RevertLeftOpenOnConflict_FailsAsRevert()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile(TempRepo.InitialFile, $"first{Lf}").Stage(TempRepo.InitialFile).Commit("Edit first")
            .AddFile(TempRepo.InitialFile, $"second{Lf}").Stage(TempRepo.InitialFile).Commit("Edit second")
            .Revert("HEAD~1");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoOperationInProgress());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A feature branch and main each add a file of their own, and merging the feature branch stops before
    //          the merge commit, as git merge --no-commit does; there is no conflict, and nobody commits or aborts it.
    // Behavior: The check fails and names the merge, and its Fix line does not tell the reader to resolve conflicts
    //           that do not exist: it says "once any conflicts are resolved and staged", with the same two commands.
    // Assertion: The snapshot's message names "a merge" and "once any conflicts", with git merge --continue and
    //            git merge --abort, and Files is empty.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoOperationInProgress_MergeStoppedBeforeCommit_FailsAsMerge()
    {
        // Arrange
        const string featureFile = "feature.txt";
        const string mainFile = "main.txt";
        using var repo = TempRepo.Create();
        repo.Diverge(
                Feature,
                onFeature: static branch => branch.AddFile(featureFile).Stage(featureFile),
                onMain: static branch => branch.AddFile(mainFile).Stage(mainFile))
            .MergeWithoutCommit(Feature);

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoOperationInProgress());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A feature branch and main both change the same line of readme.txt, rebasing the feature branch onto main
    //          stops on the conflict, and the agent aborts the rebase, as git rebase --abort does.
    // Behavior: The check passes: an aborted rebase leaves nothing in progress.
    // Assertion: The shared healthy snapshot: a healthy result with no files and the message
    //            "NoOperationInProgress: OK.".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoOperationInProgress_RebaseAborted_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();
        DivergeOnInitialFile(repo).Checkout(Feature).Rebase(TempRepo.MainBranch).AbortRebase();

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoOperationInProgress());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoOperationInProgress), result);
    }

    /// <summary>
    /// A feature branch and main each commit their own text for readme.txt, so any operation that brings one into the
    /// other stops on a conflict. main is left checked out.
    /// </summary>
    private static TempRepo DivergeOnInitialFile(TempRepo repo)
    {
        return repo.Diverge(
            Feature,
            onFeature: static branch => branch.AddFile(TempRepo.InitialFile, $"feature{Lf}").Stage(TempRepo.InitialFile),
            onMain: static branch => branch.AddFile(TempRepo.InitialFile, $"main{Lf}").Stage(TempRepo.InitialFile));
    }
}
