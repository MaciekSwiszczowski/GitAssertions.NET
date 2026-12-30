using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests.Checks;

/// <summary>
/// Pins <see cref="GitAssert.NoNameClashes"/>. Names in one folder that differ only in letter case fail the check: two
/// files, a file and a folder, or one folder in two spellings. Linux keeps such names apart, and Windows takes them for
/// one.
/// </summary>
/// <remarks>
/// Every test ends in a snapshot (<see cref="CheckResultSnapshot"/>) and asserts nothing else. The healthy scenarios
/// share NoNameClashes.IsHealthy.verified.txt. The names are put into the index only
/// (<see cref="TempRepo.TrackAsync"/>), because a disk on Windows cannot hold them. The check never reads the disk, so
/// the tests are the same on every system. That the offered commands work is pinned by NameClashCommandsTests.
/// </remarks>
public sealed class NoNameClashesTests
{
    // Trigger: An agent works in a repository created with git init, before anything was added.
    // Behavior: Git tracks no name yet, so none can clash, and the check passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoNameClashes_RepositoryWithNoCommits_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoNameClashes());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoNameClashes), result);
    }

    // Trigger: A repository tracks README.md at the root and in docs, and files whose names are only alike.
    // Behavior: The same name in two folders is no clash, whatever its letter case, so the check passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoNameClashes_NamesDifferInMoreThanCase_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();
        await repo.TrackAsync("README.md", "docs/readme.md", "docs/a.txt", "docs/ab.txt", "docs.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoNameClashes());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoNameClashes), result);
    }

    // Trigger: A feature branch and main both change readme.txt, and the merge stops on the conflict.
    // Behavior: Git keeps three versions of the file in the index, all under one name, so nothing clashes and the check
    //           passes. NoConflicts reports the file.
    // Assertion: The shared healthy snapshot: a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoNameClashes_ConflictedFile_IsHealthy()
    {
        // Arrange
        const string feature = "feature";
        using var repo = TempRepo.Create();
        repo.Diverge(
            feature,
            onFeature: static branch => branch
                .AddFile(TempRepo.InitialFile, $"feature{Lf}")
                .Stage(TempRepo.InitialFile),
            onMain: static branch => branch.AddFile(TempRepo.InitialFile, $"main{Lf}").Stage(TempRepo.InitialFile));
        repo.Merge(feature);

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoNameClashes());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoNameClashes), result);
    }

    // Trigger: Two branches each add one of Notes.txt and notes.txt on Linux, and the merge keeps both without a
    //          conflict.
    // Behavior: A disk on Windows holds only one of them, so the check fails, on every system. It offers to rename one,
    //           and says that this throws away unstaged edits.
    // Assertion: The snapshot shows one entry with both names, git mv for the first, and git restore for the second.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoNameClashes_TwoFiles_FailsAndOffersToRenameOne()
    {
        // Arrange
        using var repo = TempRepo.Create();
        await repo.TrackAsync("Notes.txt", "notes.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoNameClashes());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A repository tracks a file Docs, and an agent on Linux adds docs/a.txt.
    // Behavior: On Windows one of the two is missing, so the check fails. It offers to rename the folder, because
    //           restoring the file over the folder could delete untracked files in it.
    // Assertion: The snapshot shows one entry, "Docs and docs/", and the three commands that rename docs.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoNameClashes_FileAndFolder_FailsAndOffersToRenameTheFolder()
    {
        // Arrange
        using var repo = TempRepo.Create();
        await repo.TrackAsync("Docs", "docs/a.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoNameClashes());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A repository tracks src/a.txt, and an agent on Linux adds Src/b.txt and Src/c.txt, which were meant for
    //          src, where there is a src/d.txt too.
    // Behavior: No file is lost on Windows, but the names confuse people everywhere, so the check fails. The two
    //           spellings are one entry, without the files below them.
    // Assertion: The snapshot shows the entry "Src/ and src/" and, as the example, the move of Src/b.txt to src/.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoNameClashes_FolderInTwoSpellings_IsOneEntryWithoutTheFilesBelowIt()
    {
        // Arrange
        using var repo = TempRepo.Create();
        await repo.TrackAsync("src/a.txt", "src/d.txt", "Src/b.txt", "Src/c.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoNameClashes());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A repository tracks É.txt, and an agent on Linux adds é.txt.
    // Behavior: Git ignores the case of A to Z only, but Windows that of every letter, so the check fails. The names
    //           are in double quotes in the commands.
    // Assertion: The snapshot shows one entry with both names, and both in quotes in the commands.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoNameClashes_LetterOutsideAscii_FailsAndQuotesTheNames()
    {
        // Arrange
        using var repo = TempRepo.Create();
        await repo.TrackAsync("É.txt", "é.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoNameClashes());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A repository has two files, a file and a folder, and two spellings of a folder that clash.
    // Behavior: Each clash is one entry, and each kind gets its own advice.
    // Assertion: The snapshot holds the message of the spec's example, character for character.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoNameClashes_EveryKindAtOnce_PrintsSpecExample()
    {
        // Arrange
        using var repo = TempRepo.Create();
        await repo.TrackAsync("Notes.txt", "notes.txt", "Docs", "docs/a.txt", "src/a.txt", "Src/b.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoNameClashes());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: Src/a.txt and src/a.txt are both tracked, and nothing else is in either folder.
    // Behavior: On Windows, git mv of the one to src/ would replace the other without a warning. So the check gives no
    //           example command, and says in words that such a file needs a new name.
    // Assertion: The snapshot shows the entry "Src/ and src/" and the advice, and no command.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoNameClashes_SameFileInBothSpellingsOfFolder_OffersNoCommandThatLosesIt()
    {
        // Arrange
        using var repo = TempRepo.Create();
        await repo.TrackAsync("Src/a.txt", "src/a.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoNameClashes());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: lib/src and lib/Src each hold files in subfolders. The subfolder new/ is in both, added/ only in
    //          lib/Src.
    // Behavior: On Linux git mv does not create a missing folder, so the example takes a file whose subfolder is there.
    // Assertion: The snapshot shows one entry, with the path from the root, and the move of lib/Src/new/b.txt, although
    //            lib/Src/added/c.txt sorts before it.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoNameClashes_FolderBelowAnotherWithSubfolder_MovesAFileWhoseFolderIsThere()
    {
        // Arrange
        using var repo = TempRepo.Create();
        await repo.TrackAsync("lib/src/new/a.txt", "lib/src/z.txt", "lib/Src/new/b.txt", "lib/Src/added/c.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoNameClashes());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A repository tracks NOTES.txt, Notes.txt and notes.txt.
    // Behavior: The three are one entry. The commands rename the first, and the next run of the check is about the
    //           rest.
    // Assertion: The snapshot shows one entry with the three names.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoNameClashes_ThreeFiles_IsOneEntry()
    {
        // Arrange
        using var repo = TempRepo.Create();
        await repo.TrackAsync("NOTES.txt", "Notes.txt", "notes.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoNameClashes());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: Two files whose names hold $(x) differ only in letter case.
    // Behavior: Such a name never goes into a command, because a shell would run what it says.
    // Assertion: The snapshot shows the entry, no command, and the note that names both.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoNameClashes_NameUnsafeInShell_IsListedWithoutACommand()
    {
        // Arrange
        using var repo = TempRepo.Create();
        await repo.TrackAsync("A$(x).txt", "a$(x).txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoNameClashes());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }
}
