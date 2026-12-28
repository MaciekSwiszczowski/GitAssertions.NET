using GitAssertions.Tests.Infrastructure;

using LibGit2Sharp;

using Meziantou.Framework;

namespace GitAssertions.Tests.Checks;

/// <summary>
/// Pins <see cref="GitAssert.NoUntrackedFiles"/> against real repositories. A file that Git does not track and does not
/// ignore fails the check, wherever it sits. Ignored files, empty folders, and changes to tracked files pass.
/// </summary>
/// <remarks>
/// Every test ends in a snapshot (<see cref="CheckResultSnapshot"/>) and asserts nothing else. The healthy scenarios
/// share NoUntrackedFiles.IsHealthy.verified.txt.
/// </remarks>
public sealed class NoUntrackedFilesTests
{
    private const string NeedsWindows = "Needs a file system that ignores letter case, as Windows has.";

    /// <summary>The gate of the tests of letter case: xUnit reads it before each of them runs.</summary>
    public static bool IsWindows => OperatingSystem.IsWindows();

    // Trigger: An agent finishes its work and leaves the repository exactly as it was committed.
    // Behavior: The check passes.
    // Assertion: The snapshot shows a healthy result with no files and the message "NoUntrackedFiles: OK.".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_CleanRepository_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoUntrackedFiles), result);
    }

    // Trigger: An agent works in a repository created with git init, before anything was committed.
    // Behavior: A repository with no commits and no files has nothing untracked, and the check passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files and the message
    //            "NoUntrackedFiles: OK.".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_RepositoryWithNoCommits_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoUntrackedFiles), result);
    }

    // Trigger: An agent creates notes.txt in the repository root and never adds it.
    // Behavior: The check fails, names the file, and offers to add it, delete it, or ignore it.
    // Assertion: The snapshot shows notes.txt in Files and the one-file message, in the singular.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_NewFileInRoot_FailsAndListsIt()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("notes.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: An agent leaves tmp/notes.txt and "docs/my notes.md" behind, in two folders Git has never seen.
    // Behavior: The check fails and prints exactly the spec's NoUntrackedFiles example.
    // Assertion: The snapshot's message is the spec example character for character, the path with a space quoted
    //            in the command.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_TwoFilesInNewFolders_PrintsSpecExample()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("tmp/notes.txt").AddFile("docs/my notes.md");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: An agent creates a folder tree, tmp/a.txt and tmp/sub/deeper/b.txt, and adds none of it.
    // Behavior: The check lists every file in the tree by its full path, not the folder tmp/ alone, so the fix
    //           commands name real files.
    // Assertion: The snapshot lists tmp/a.txt and tmp/sub/deeper/b.txt, in Files, the entries, and the command.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_FilesDeepInNewFolder_ListsEachFileNotTheFolder()
    {
        // Arrange
        // The check matches git status --untracked-files=all, which lists each file in a new folder; the default
        // mode lists only the folder: https://git-scm.com/docs/git-status
        using var repo = TempRepo.Create();
        repo.AddFile("tmp/a.txt").AddFile("tmp/sub/deeper/b.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A build leaves a file that a committed .gitignore rule matches.
    // Behavior: Ignored files are what the ignore rules are for, so the check passes.
    // Assertion: Every row matches the shared healthy snapshot: a healthy result with no files.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData("*.log", "debug.log")]
    [InlineData("bin/", "bin/Debug/app.dll")]
    [InlineData("/build", "build/output/report.txt")]
    public async Task NoUntrackedFiles_FileMatchingCommittedIgnoreRule_IsHealthy(string pattern, string path)
    {
        // Arrange
        // One row per gitignore pattern shape: a glob, a trailing slash (a folder and all below it), and a leading
        // slash (anchored to the folder of the .gitignore): https://git-scm.com/docs/gitignore
        using var repo = TempRepo.Create();
        repo.AddGitIgnore(pattern).Stage(".gitignore").Commit("Ignore build output").AddFile(path);

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoUntrackedFiles), result);
    }

    // Trigger: A repository ignores every bin or Bin folder but brings tools/bin back, and an agent creates
    //          tools/bin/run.txt and never adds it.
    // Behavior: The folder is not ignored, so its new file is untracked, as in git status, and the check fails.
    // Assertion: The snapshot lists tools/bin/run.txt in Files and the one-file message.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_NewFileInFolderBroughtBackByNegatedRule_FailsAndListsIt()
    {
        // Arrange
        // libgit2 does not see that the second rule negates the first, and throws it away:
        // https://github.com/libgit2/libgit2/issues/7284
        using var repo = TempRepo.Create();
        repo.AddGitIgnore("[Bb]in/", "!/tools/bin/").Stage(".gitignore").Commit("Ignore build output but the tools");
        repo.AddFile("tools/bin/run.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: The root .gitignore ignores every packages folder, src/.gitignore brings src/packages back, and an agent
    //          creates src/packages/list.txt and never adds it.
    // Behavior: A deeper .gitignore wins over the one above it, so the new file is untracked, as in git status, and the
    //           check fails.
    // Assertion: The snapshot lists src/packages/list.txt in Files and the one-file message.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_NewFileInFolderBroughtBackByNestedGitIgnore_FailsAndListsIt()
    {
        // Arrange
        // libgit2 looks for the negated rule in the same file only, finds none, and throws the ! rule away:
        // https://github.com/libgit2/libgit2/issues/7284
        using var repo = TempRepo.Create();
        repo.AddGitIgnore("packages/").AddFile("src/.gitignore", $"!packages/{Lf}");
        repo.Stage(".gitignore", "src/.gitignore").Commit("Ignore packages but those in src");
        repo.AddFile("src/packages/list.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: bin/ is ignored, but bin/app.dll was committed before that. A build leaves bin/notes.txt, which a ! rule
    //          matches.
    // Behavior: Nothing brings back a file whose folder is ignored, so the new file is ignored, as in git status, and
    //           the check passes.
    // Assertion: Every row matches the shared healthy snapshot: a healthy result with no files.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData("!*.txt")]
    [InlineData("!bin/notes.txt")]
    public async Task NoUntrackedFiles_NewFileMatchingNegatedRuleInIgnoredFolder_IsHealthy(string negatedRule)
    {
        // Arrange
        // "It is not possible to re-include a file if a parent directory of that file is excluded":
        // https://git-scm.com/docs/gitignore. The tracked file matters: without one, libgit2 never looks into bin/.
        using var repo = TempRepo.Create();
        repo.AddFile("bin/app.dll").Stage("bin/app.dll").Commit("Add build output");
        repo.AddGitIgnore("bin/", negatedRule).Stage(".gitignore").Commit("Ignore build output");
        repo.AddFile("bin/notes.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoUntrackedFiles), result);
    }

    // Trigger: An agent creates empty folders and puts no file in them.
    // Behavior: Git tracks files, not folders, so an empty folder is not untracked, as in git status.
    // Assertion: The snapshot shows a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_EmptyFolders_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();
        Directory.CreateDirectory(Path.Combine(repo.Root, "empty", "nested"));

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoUntrackedFiles), result);
    }

    // Trigger: An agent edits one tracked file, deletes another, and stages a new one, but leaves nothing untracked.
    // Behavior: Edits and deletes are the unstaged-changes check's business, and a staged file is not untracked, so
    //           this check passes.
    // Assertion: The snapshot shows a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_OnlyTrackedOrStagedChanges_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("edited.txt").AddFile("deleted.txt").Stage("edited.txt", "deleted.txt").Commit("Add two files");
        repo.AddFile("edited.txt", $"changed{Lf}").Delete("deleted.txt").AddFile("staged.txt").Stage("staged.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoUntrackedFiles), result);
    }

    // Trigger: An agent moves readme.txt to docs/readme.txt with a file operation, not with git mv.
    // Behavior: As in git status, the new path is untracked and is listed; the missing old path is left to the
    //           unstaged-changes check, not paired with it as a rename.
    // Assertion: The snapshot lists docs/readme.txt alone, as an untracked file, not as a rename.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_FileMovedWithoutGit_ListsNewPath()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("docs/readme.txt", $"initial{Lf}").Delete(TempRepo.InitialFile);

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: On Windows, an agent renames Readme.md to README.md in the file explorer, not with git mv.
    // Behavior: The index still says Readme.md. Git ignores letter case there (core.ignorecase), so git status is
    //           clean, and the check passes.
    // Assertion: The shared healthy snapshot. Skipped elsewhere: where letter case counts, these are two files.
    // https://git-scm.com/docs/git-config#Documentation/git-config.txt-coreignoreCase
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds, Skip = NeedsWindows, SkipUnless = nameof(IsWindows))]
    public async Task NoUntrackedFiles_FileRenamedOnlyInLetterCase_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("Readme.md").Stage("Readme.md").Commit("Add Readme.md");
        File.Move(Path.Combine(repo.Root, "Readme.md"), Path.Combine(repo.Root, "README.md"));

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoUntrackedFiles), result);
    }

    // Trigger: Two people committed to one folder, one as src/b.txt and one as Src/a.txt. A clone on Windows puts both
    //          files into a single folder.
    // Behavior: Whichever spelling the folder on disk has, both files are tracked, as in git status, and the check
    //           passes.
    // Assertion: The shared healthy snapshot. Skipped elsewhere: where letter case counts, these are two folders.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds, Skip = NeedsWindows, SkipUnless = nameof(IsWindows))]
    public async Task NoUntrackedFiles_IndexSpellsOneFolderTwoWays_IsHealthy()
    {
        // Arrange
        // Staging would take the spelling on disk for both files, so Src/a.txt goes into the index directly.
        using var repo = TempRepo.Create();
        repo.AddFile("src/b.txt").AddFile("src/a.txt").Stage("src/b.txt");
        var blob = repo.Repo.ObjectDatabase.CreateBlob(Path.Combine(repo.Root, "src", "a.txt"));
        repo.Repo.Index.Add(blob, "Src/a.txt", Mode.NonExecutableFile);
        repo.Repo.Index.Write();
        repo.Commit("Add src/b.txt and Src/a.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoUntrackedFiles), result);
    }

    // Trigger: On Windows, an agent renames Été.txt to été.txt in the file explorer, not with git mv.
    // Behavior: Git ignores the letter case of A to Z only, so it does not know été.txt, and git status lists it. The
    //           check fails and lists it too.
    // Assertion: The snapshot lists été.txt in Files and the one-file message. Skipped elsewhere: a system where
    //            letter case counts would list it for that reason alone.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds, Skip = NeedsWindows, SkipUnless = nameof(IsWindows))]
    public async Task NoUntrackedFiles_FileRenamedOnlyInCaseOfAccentedLetter_FailsAndListsIt()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("Été.txt").Stage("Été.txt").Commit("Add Été.txt");
        File.Move(Path.Combine(repo.Root, "Été.txt"), Path.Combine(repo.Root, "été.txt"));

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: On Windows, .gitignore ignores every bin or Bin folder but brings tools/bin back. The folder on disk is
    //          tools/Bin, and an agent creates run.txt in it and never adds it.
    // Behavior: Git ignores letter case in rules there too, so the folder is not ignored, git status lists the file,
    //           and the check fails.
    // Assertion: The snapshot lists tools/Bin/run.txt in Files and the one-file message. Skipped elsewhere: where
    //            letter case counts, the rule does not match the folder.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds, Skip = NeedsWindows, SkipUnless = nameof(IsWindows))]
    public async Task NoUntrackedFiles_FolderBroughtBackInOtherLetterCase_FailsAndListsNewFile()
    {
        // Arrange
        // libgit2 throws the second rule away: https://github.com/libgit2/libgit2/issues/7284
        using var repo = TempRepo.Create();
        repo.AddGitIgnore("[Bb]in/", "!/tools/bin/").Stage(".gitignore").Commit("Ignore build output but the tools");
        repo.AddFile("tools/Bin/run.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A developer keeps the Git data outside the working folder (git init --separate-git-dir), and an agent
    //          leaves notes.txt in the working folder.
    // Behavior: The check looks at the working folder, not at the folder that holds the Git data, and lists the file.
    // Assertion: The snapshot lists notes.txt alone, and the one-file message.
    // https://git-scm.com/docs/git-init#Documentation/git-init.txt---separate-git-dirgit-dir
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_GitDataOutsideWorkingFolder_ListsNewFileInWorkingFolder()
    {
        // Arrange
        using var folder = TemporaryDirectory.Create();
        await GitCli.RunAsync(
            folder.FullPath,
            ["init", "--separate-git-dir", "data.git", "work"],
            TempRepo.GitCliSignature,
            TestContext.Current.CancellationToken);
        await folder.CreateTextFileAsync("work/notes.txt", $"content{Lf}", TestContext.Current.CancellationToken);

        // Act
        var result = BothWays.Run(folder.GetFullPath("work"), static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A cloned repository holds an untracked file named "$(rm -rf ~).txt", next to a plain tmp/notes.txt.
    // Behavior: The check lists both files, but only the plain one goes into the fix command, and a note names the
    //           other to handle by hand, so pasting a command into a shell cannot run the name. (Windows can hold this
    //           name; a newline in it, as in the spec's example, is covered by the message tests.)
    // Assertion: The snapshot lists both in Files and in the entries, tmp/notes.txt alone in the command, and
    //            "$(rm -rf ~).txt" alone in the note.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_FileNamedAsShellCommandNextToPlainFile_LeavesItOutOfCommands()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("$(rm -rf ~).txt").AddFile("tmp/notes.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A cloned repository holds one untracked file, named "$(rm -rf ~).txt", and nothing else is untracked.
    // Behavior: No path is shell-safe, so no command line is printed: the entry, the sentence-only advice to ignore
    //           the file, which holds no command, and the note.
    // Assertion: The snapshot has no "Fix:" and no "git" line, and "$(rm -rf ~).txt" is in the entry and the note.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoUntrackedFiles_OnlyFileNamedAsShellCommand_PrintsNoCommands()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("$(rm -rf ~).txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoUntrackedFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }
}
