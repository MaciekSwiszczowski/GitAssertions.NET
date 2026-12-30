using System.Text;

using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests.Checks;

/// <summary>
/// Pins <see cref="GitAssert.NoTrackedIgnoredFiles"/> against real repositories. A tracked file that an ignore rule
/// matches fails the check, whether it was committed before the rule or forced in past it. A folder is listed as one
/// entry when it is ignored itself and so is every tracked file in it. These pass:
/// <list type="bullet">
/// <item>a tracked file that no rule matches;</item>
/// <item>an ignored file that nobody tracks;</item>
/// <item>a file that a <c>!</c> rule brings back.</item>
/// </list>
/// </summary>
/// <remarks>
/// Every test ends in a snapshot (<see cref="CheckResultSnapshot"/>) and asserts nothing else. The healthy scenarios
/// share NoTrackedIgnoredFiles.IsHealthy.verified.txt.
/// </remarks>
public sealed class NoTrackedIgnoredFilesTests
{
    // Trigger: An agent finishes its work in a repository whose only tracked file is the one from the first commit.
    // Behavior: The check passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files and the message
    //            "NoTrackedIgnoredFiles: OK.".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_CleanRepository_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: An agent works in a repository created with git init, before anything was committed.
    // Behavior: A repository with no commits tracks nothing, so no tracked file can match an ignore rule, and the check
    //           passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files and the message
    //            "NoTrackedIgnoredFiles: OK.".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_RepositoryWithNoCommits_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: A repository ignores *.log and tracks src/app.txt, which that rule does not match.
    // Behavior: A tracked file no rule matches is the normal case, so the check passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_TrackedFileNoRuleMatches_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddGitIgnore("*.log").AddFile("src/app.txt").Stage(".gitignore", "src/app.txt").Commit("Add app");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: A build leaves debug.log, which a committed *.log rule matches, and nobody adds it.
    // Behavior: An ignored file that Git does not track is what ignore rules are for, so the check passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_IgnoredFileNobodyTracks_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddGitIgnore("*.log").Stage(".gitignore").Commit("Ignore logs").AddFile("debug.log");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: debug.log was committed, and a *.log rule was added to .gitignore afterwards.
    // Behavior: An ignore rule does not untrack a file Git already tracks, so the check fails, lists the file, and
    //           says how to find the rule and keep the file. It gives no command that stops tracking it, because the
    //           next pull would delete it from everyone else's disk.
    // Assertion: The snapshot lists debug.log in Files and the one-path message, in the singular.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_FileCommittedBeforeIgnoreRule_FailsAndListsIt()
    {
        // Arrange
        // An ignore rule only hides untracked files; a file already in the index stays tracked:
        // https://git-scm.com/docs/gitignore
        using var repo = TempRepo.Create();
        repo.AddFile("debug.log").Stage("debug.log").Commit("Add log");
        IgnoreAfterTheFact(repo, "*.log");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: An agent forces config/local.settings.json past a *.settings.json rule with git add -f and commits it.
    // Behavior: The file is tracked although a rule matches it, so the check fails and lists it.
    // Assertion: The snapshot lists config/local.settings.json in Files and in the message.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_FileForceAddedPastIgnoreRule_FailsAndListsIt()
    {
        // Arrange
        // git add -f stages a file an ignore rule matches: https://git-scm.com/docs/git-add
        using var repo = TempRepo.Create();
        repo.AddGitIgnore("*.settings.json").Stage(".gitignore").Commit("Ignore local settings");
        repo.AddFile("config/local.settings.json").StageForced("config/local.settings.json").Commit("Force settings");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A developer committed debug.log, ignored *.log afterwards, and then deleted the file on disk without
    //          staging the delete.
    // Behavior: The index still holds the file, so git ls-files -i -c lists it, and the check fails.
    // Assertion: The snapshot lists debug.log and the check-ignore command, with the count in the singular.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_IgnoredFileDeletedFromDisk_FailsAndListsIt()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("debug.log").Stage("debug.log").Commit("Add debug.log");
        repo.AddGitIgnore("*.log").Stage(".gitignore").Commit("Ignore logs").Delete("debug.log");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: Twelve build files under bin/ and secrets.json were committed before .gitignore listed bin/ and
    //          secrets.json.
    // Behavior: The check fails and prints exactly the spec's NoTrackedIgnoredFiles example: bin/ is one entry that
    //           counts its files, secrets.json is its own entry, and one command shows the rules that match both.
    // Assertion: The snapshot's message is the spec example character for character, and Files lists all thirteen
    //            files, not the folder.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_BuildFolderAndSecretCommittedBeforeRules_PrintsSpecExample()
    {
        // Arrange
        using var repo = TempRepo.Create();
        string[] buildFiles =
        [
            .. new[] { "Debug", "Release" }.SelectMany(static configuration =>
                Enumerable.Range(1, 6).Select(index => $"bin/{configuration}/lib{index}.dll")),
        ];
        foreach (var path in buildFiles)
        {
            repo.AddFile(path);
        }

        repo.AddFile("secrets.json").Stage([.. buildFiles, "secrets.json"]).Commit("Add build output and secrets");
        IgnoreAfterTheFact(repo, "bin/", "secrets.json");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A project at src/App has its bin/Debug and obj output committed, before .gitignore listed bin/ and obj/.
    // Behavior: Each build folder is one entry, the topmost ignored folder (src/App/bin/, not src/App/bin/Debug/),
    //           and one file prints as "(1 file)".
    // Assertion: The snapshot lists src/App/bin/ (2 files) and src/App/obj/ (1 file), and Files holds the three
    //            files; src/App/Program.cs, which no rule matches, is not mentioned.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_BinAndObjUnderProject_GroupsEachTopmostFolder()
    {
        // Arrange
        using var repo = TempRepo.Create();
        string[] paths =
        [
            "src/App/Program.cs",
            "src/App/bin/Debug/app.dll",
            "src/App/bin/Debug/app.pdb",
            "src/App/obj/project.assets.json",
        ];
        foreach (var path in paths)
        {
            repo.AddFile(path);
        }

        repo.Stage(paths).Commit("Add project and build output");
        IgnoreAfterTheFact(repo, "bin/", "obj/");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A repository ignores *.log but brings keep.log back with a !keep.log rule, and tracks keep.log.
    // Behavior: A negated rule un-ignores the file, so it is not a tracked ignored file and the check passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_FileBroughtBackByNegatedRule_IsHealthy()
    {
        // Arrange
        // A rule that starts with ! re-includes a file an earlier rule excluded: https://git-scm.com/docs/gitignore
        using var repo = TempRepo.Create();
        repo.AddFile("keep.log").Stage("keep.log").Commit("Add log");
        IgnoreAfterTheFact(repo, "*.log", "!keep.log");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: A repository ignores every bin or Bin folder but brings one back by its path, and tracks a file in it.
    // Behavior: The folder is not ignored, so its tracked file is not a tracked ignored file, and the check passes.
    // Assertion: Every row matches the shared healthy snapshot: a healthy result with no files.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData("!/tools/bin/", "tools/bin/run.txt")]
    [InlineData(@"!/app/\[id\]/bin/", "app/[id]/bin/run.txt")]
    public async Task NoTrackedIgnoredFiles_FolderBroughtBackByNegatedRule_IsHealthy(string negatedRule, string path)
    {
        // Arrange
        // libgit2 does not see that the second rule negates the first, and throws it away:
        // https://github.com/libgit2/libgit2/issues/7284. In the second row the backslashes make the brackets plain
        // characters, so the rule holds no wildcard, although it looks as if it did.
        using var repo = TempRepo.Create();
        repo.AddFile(path).Stage(path).Commit("Add a tool");
        IgnoreAfterTheFact(repo, "[Bb]in/", negatedRule);

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: On Windows, where Git ignores letter case, a repository ignores every bin or Bin folder but brings
    //          /tools/bin/ back, and tracks a file in the folder, which is called tools/Bin.
    // Behavior: The rule brings the folder back in any letter case, so its file is not ignored, and the check passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_FolderBroughtBackInOtherLetterCase_IsHealthy()
    {
        // Arrange
        // Git ignores letter case where core.ignorecase says so, which git init sets by the file system:
        // https://git-scm.com/docs/git-config#Documentation/git-config.txt-coreignoreCase
        // libgit2 throws the second rule away: https://github.com/libgit2/libgit2/issues/7284
        using var repo = TempRepo.Create();
        repo.Repo.Config.Set("core.ignorecase", true);
        repo.AddFile("tools/Bin/run.txt").Stage("tools/Bin/run.txt").Commit("Add a tool");
        IgnoreAfterTheFact(repo, "[Bb]in/", "!/tools/bin/");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: A repository ignores every bin or Bin folder but brings tools/bin back, and tracks tools/bin/run.txt. An
    //          agent deletes that file from the disk and does not stage the delete.
    // Behavior: The index still holds the file, and no rule ignores it, so the check passes. The delete is the
    //           unstaged-changes check's business.
    // Assertion: The shared healthy snapshot: a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_FileDeletedFromFolderBroughtBackByNegatedRule_IsHealthy()
    {
        // Arrange
        // libgit2 throws the second rule away: https://github.com/libgit2/libgit2/issues/7284
        using var repo = TempRepo.Create();
        repo.AddFile("tools/bin/run.txt").Stage("tools/bin/run.txt").Commit("Add a tool");
        IgnoreAfterTheFact(repo, "[Bb]in/", "!/tools/bin/");
        repo.Delete("tools/bin/run.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: A .gitignore ignores every packages folder, a deeper one brings the packages folder beside it back, and a
    //          file in that folder is tracked. In the second row the deeper folder is a route group of a web app,
    //          src/(app), and its .gitignore sorts before the one above it.
    // Behavior: A deeper .gitignore wins over the one above it, so the file is not ignored, and the check passes.
    // Assertion: Every row matches the shared healthy snapshot: a healthy result with no files.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData("", "src/")]
    [InlineData("src/", "src/(app)/")]
    public async Task NoTrackedIgnoredFiles_FolderBroughtBackByNestedGitIgnore_IsHealthy(
        string folder, string deeperFolder)
    {
        // Arrange
        // libgit2 looks for the negated rule in the same file only, finds none, and throws the ! rule away:
        // https://github.com/libgit2/libgit2/issues/7284
        using var repo = TempRepo.Create();
        repo.AddFile($"{deeperFolder}packages/list.txt").Stage($"{deeperFolder}packages/list.txt");
        repo.AddFile($"{folder}.gitignore", $"packages/{Lf}").AddFile($"{deeperFolder}.gitignore", $"!packages/{Lf}");
        repo.Stage($"{folder}.gitignore", $"{deeperFolder}.gitignore").Commit("Ignore packages but one");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: The root .gitignore ignores every packages folder, and app/[id]/.gitignore, in a folder named as web
    //          frameworks name a route, brings app/[id]/packages back. A file in it is committed.
    // Behavior: The brackets are part of the folder's name and no wildcard, so the rule applies to that folder. The file
    //           is not ignored, as git ls-files -i -c says, and the check passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_FolderWithBracketsBroughtBackByNestedGitIgnore_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("app/[id]/packages/list.txt").AddFile("app/[id]/.gitignore", $"!packages/{Lf}");
        repo.Stage("app/[id]/packages/list.txt", "app/[id]/.gitignore").Commit("Add packages");
        IgnoreAfterTheFact(repo, "packages/");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: src/.gitignore starts with a byte order mark, as Windows PowerShell saves UTF-8, and its first rule brings
    //          back src/packages, which the root .gitignore ignores.
    // Behavior: Git skips the mark, so the rule counts, the tracked file in src/packages is not ignored, and the check
    //           passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_GitIgnoreStartsWithByteOrderMark_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("src/packages/list.txt").AddFile("src/.gitignore", $"\uFEFF!packages/{Lf}");
        repo.Stage("src/packages/list.txt", "src/.gitignore").Commit("Add packages");
        IgnoreAfterTheFact(repo, "packages/");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: An agent writes docs/.gitignore with > in Windows PowerShell, which saves it as UTF-16, in a repository
    //          whose root and src folders have a .gitignore with ! rules.
    // Behavior: Git reads no rule from a UTF-16 file, and the files around it count as before: src/bin is brought back,
    //           docs/debug.log is not ignored, and the check passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_GitIgnoreSavedAsUtf16_IsHealthy()
    {
        // Arrange
        // Out-File, and so >, writes UTF-16 in Windows PowerShell:
        // https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_character_encoding
        using var repo = TempRepo.Create();
        repo.AddFile("src/bin/run.txt").AddFile("docs/debug.log").AddFile("src/.gitignore", $"!bin/{Lf}");
        await File.WriteAllTextAsync(
            Path.Combine(repo.Root, "docs", ".gitignore"),
            $"*.log{CrLf}*.log{CrLf}",
            Encoding.Unicode,
            TestContext.Current.CancellationToken);
        repo.Stage("src/bin/run.txt", "docs/debug.log", "src/.gitignore", "docs/.gitignore").Commit("Add files");
        IgnoreAfterTheFact(repo, "[Bb]in/", "!/tools/bin/");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: debug.log is tracked although .gitignore says *.log, and an agent deletes .gitignore from the disk.
    // Behavior: Git reads the rules from the working tree, where there are none left, so the check passes. The deleted
    //           file is the unstaged-changes check's business.
    // Assertion: The shared healthy snapshot: a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_GitIgnoreDeletedFromDisk_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("debug.log").Stage("debug.log").Commit("Add log");
        IgnoreAfterTheFact(repo, "*.log");
        repo.Delete(".gitignore");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: The root .gitignore ignores every bin or Bin folder and brings tools/bin back, but tools/.gitignore
    //          ignores bin/ again, and tools/bin/run.txt is tracked.
    // Behavior: The deepest .gitignore has the last word, so the file is ignored, and the check fails and lists it.
    // Assertion: The snapshot lists tools/bin/run.txt in Files, and tools/bin/ (1 file) as the one entry.
    //            Known gap: the rule !/tools/bin/ that the message names keeps nothing here. It would have to be !/bin/ in
    //            tools/.gitignore, the file that git check-ignore names.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_FolderBroughtBackThenIgnoredDeeper_FailsAndListsIt()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("tools/bin/run.txt").Stage("tools/bin/run.txt").Commit("Add a tool");
        repo.AddFile("tools/.gitignore", $"bin/{Lf}").Stage("tools/.gitignore");
        IgnoreAfterTheFact(repo, "[Bb]in/", "!/tools/bin/");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: logs/app.log is committed, and then .gitignore gets two rules: secrets\, with a backslash typed instead of
    //          the slash, and logs/ in the next line.
    // Behavior: To Git the first rule matches nothing, and the second one ignores the log, so the check reports it.
    //           libgit2 joins the two lines, and would not call the log ignored.
    // Assertion: The snapshot lists logs/app.log as the folder logs/ with one file.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_RuleBelowOneThatEndsInBackslash_FailsAndListsIt()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("logs/app.log").Stage("logs/app.log").Commit();
        repo.AddFile(".gitignore", $@"secrets\{Lf}logs/{Lf}").Stage(".gitignore").Commit();

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: bin/keep.txt and bin/app.dll are tracked, and .gitignore says bin/* and !bin/keep.txt.
    // Behavior: The rule matches what is inside bin/, not bin/ itself, so the folder is not one entry: grouping it
    //           would untrack keep.txt too. keep.txt passes, and app.dll is an entry of its own.
    // Assertion: The snapshot lists bin/app.dll alone, in Files, the entry, and the command; keep.txt and the folder
    //            bin/ are not mentioned.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_FolderContentsIgnoredButOneFileKept_ListsOnlyTheIgnoredFile()
    {
        // Arrange
        // "bin/*" matches the files in bin/ and not the folder, which is why "!bin/keep.txt" can bring a file back; with
        // "bin/" the folder is ignored and nothing in it can be: https://git-scm.com/docs/gitignore
        using var repo = TempRepo.Create();
        repo.AddFile("bin/keep.txt").AddFile("bin/app.dll").Stage("bin/keep.txt", "bin/app.dll").Commit("Add bin");
        IgnoreAfterTheFact(repo, "bin/*", "!bin/keep.txt");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: src/Debug/ holds source code and is committed, and a [Dd]ebug/ rule matches it. An agent then forces .env
    //          past its own rule with git add -f and does not commit it.
    // Behavior: Nobody else has .env, so the message offers to untrack it. Untracking src/Debug/ would delete it from
    //           everyone else's disk, so the message says how to keep the folder, and no command untracks it.
    // Assertion: The snapshot is the spec's example of a staged file and a committed folder: git rm takes .env alone,
    //            and git check-ignore takes src/Debug alone.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_CommittedFolderAndStagedFile_GivesEachItsOwnAdvice()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("src/Debug/DebugSink.cs").Stage("src/Debug/DebugSink.cs").Commit("Add the debug sink");
        IgnoreAfterTheFact(repo, "[Dd]ebug/", ".env");
        repo.AddFile(".env").StageForced(".env");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: src/Debug/ is committed although a [Dd]ebug/ rule matches it, and an agent forces a new file into it with
    //          git add -f and does not commit it.
    // Behavior: The folder is one entry, and a command would take all of it, the committed file too. So it counts as
    //           committed, and no command untracks it.
    // Assertion: The snapshot lists src/Debug/ (2 files) with the advice for a committed folder, and holds no git rm
    //            command.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_FolderWithCommittedAndStagedFile_CountsAsCommitted()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("src/Debug/DebugSink.cs").Stage("src/Debug/DebugSink.cs").Commit("Add the debug sink");
        IgnoreAfterTheFact(repo, "[Dd]ebug/");
        repo.AddFile("src/Debug/New.cs").StageForced("src/Debug/New.cs");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: app/[id]/bin/, in a folder named as web frameworks name a route, is committed, and a bin/ rule matches it.
    // Behavior: In a .gitignore, [id] matches one letter and not the folder of that name, so a rule with the path as it
    //           is would keep nothing. The message says to add a rule, and does not write it.
    // Assertion: The snapshot has the sentence without a rule in it, no command, and the note that names the folder.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_CommittedFolderWithBracketsInName_GivesAdviceWithoutTheRule()
    {
        // Arrange
        // https://git-scm.com/docs/gitignore: the range notation, such as [a-zA-Z], matches one character in the range.
        using var repo = TempRepo.Create();
        repo.AddFile("app/[id]/bin/run.txt").Stage("app/[id]/bin/run.txt").Commit("Add a tool");
        IgnoreAfterTheFact(repo, "bin/");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: src/Debug/ holds source code and is committed, a [Dd]ebug/ rule matches it, and an agent follows the
    //          message: it adds the rule that the message names to .gitignore, below the one that matches.
    // Behavior: The folder is not ignored any more, and the check passes.
    // Assertion: The shared healthy snapshot: a healthy result with no files.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_AdviceToKeepCommittedFolderFollowed_IsHealthy()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("src/Debug/DebugSink.cs").Stage("src/Debug/DebugSink.cs").Commit("Add the debug sink");
        IgnoreAfterTheFact(repo, "[Dd]ebug/");
        var message = GitAssert.Open(repo.Root).NoTrackedIgnoredFiles().Message;
        repo.AddGitIgnore(message.Split("keep it: add ")[1].Split(" to .gitignore")[0]);

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.NoTrackedIgnoredFiles), result);
    }

    // Trigger: notes.tmp was committed, and the rule *.tmp sits only in .git/info/exclude, this clone's own ignore file.
    // Behavior: The check reads every ignore source git ls-files -i -c --exclude-standard reads, so it fails and lists
    //           notes.tmp.
    // Assertion: The snapshot lists notes.tmp in Files and the one-path message.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_RuleOnlyInInfoExclude_FailsAndListsFile()
    {
        // Arrange
        // .git/info/exclude holds patterns that apply to this clone only: https://git-scm.com/docs/gitignore
        using var repo = TempRepo.Create();
        repo.AddFile("notes.tmp").Stage("notes.tmp").Commit("Add notes");
        await File.AppendAllTextAsync(
            Path.Combine(repo.Root, ".git", "info", "exclude"),
            $"*.tmp{Lf}",
            TestContext.Current.CancellationToken);

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: Somebody works in a linked worktree, a second working folder that git worktree add made. notes.tmp was
    //          committed, and the rule *.tmp sits only in .git/info/exclude of the first one.
    // Behavior: Git reads that file for all worktrees of a repository, so the check fails and lists notes.tmp.
    // Assertion: The snapshot lists notes.tmp in Files and the one-path message.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_RuleOnlyInInfoExcludeOfMainWorktree_FailsAndListsFile()
    {
        // Arrange
        // info/exclude is one of the files that all worktrees share:
        // https://git-scm.com/docs/gitrepository-layout#Documentation/gitrepository-layout.txt-infoexclude
        using var repo = TempRepo.Create();
        repo.AddFile("notes.tmp").Stage("notes.tmp").Commit("Add notes");
        await File.AppendAllTextAsync(
            Path.Combine(repo.Root, ".git", "info", "exclude"),
            $"*.tmp{Lf}",
            TestContext.Current.CancellationToken);
        await repo.GitAsync("worktree", "add", "second");

        // Act
        var result = BothWays.Run(Path.Combine(repo.Root, "second"), static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: secrets/key.txt was committed before the rule for its folder. A sparse checkout leaves the folder out, so
    //          the file is in the index but not on disk.
    // Behavior: Git goes by the index here, as git ls-files -i -c --exclude-standard does, so the check fails and lists
    //           the folder.
    // Assertion: The snapshot lists secrets/key.txt in Files and one line for the folder in the message.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_IgnoredFileLeftOutBySparseCheckout_FailsAndListsIt()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("src/a.txt").AddFile("secrets/key.txt").Stage("src/a.txt", "secrets/key.txt").Commit("Add files");
        IgnoreAfterTheFact(repo, "secrets/");

        // With --cone, the default since Git 2.37, the files in the root stay, .gitignore among them:
        // https://git-scm.com/docs/git-sparse-checkout
        await repo.GitAsync("sparse-checkout", "init", "--cone");
        await repo.GitAsync("sparse-checkout", "set", "src");

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: cache.bak was committed, and the rule *.bak sits only in the file core.excludesFile names, the user's
    //          own ignore file for every repository.
    // Behavior: The check reads every ignore source git ls-files -i -c --exclude-standard reads, so it fails and lists
    //           cache.bak.
    // Assertion: The snapshot lists cache.bak in Files and the one-path message.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task NoTrackedIgnoredFiles_RuleOnlyInCoreExcludesFile_FailsAndListsFile()
    {
        // Arrange
        // core.excludesFile names a file of patterns that apply in every repository of the user, and is read after the
        // repository's own sources: https://git-scm.com/docs/gitignore. It is set in the repository's own config here:
        // the test process hides the machine's and the user's config, which is where it normally lives.
        using var repo = TempRepo.Create();
        repo.AddFile("cache.bak").Stage("cache.bak").Commit("Add cache");
        var excludesFile = Path.Combine(repo.Root, ".git", "global-excludes");
        await File.WriteAllTextAsync(excludesFile, $"*.bak{Lf}", TestContext.Current.CancellationToken);
        repo.Repo.Config.Set("core.excludesFile", excludesFile);

        // Act
        var result = BothWays.Run(repo.Root, static git => git.NoTrackedIgnoredFiles());

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    /// <summary>
    /// Adds the patterns to .gitignore and commits it, after the files they match were committed, so the files are
    /// tracked although a rule matches them.
    /// </summary>
    private static void IgnoreAfterTheFact(TempRepo repo, params string[] patterns)
    {
        repo.AddGitIgnore(patterns).Stage(".gitignore").Commit("Add ignore rules");
    }
}
