using GitAssertions.Tests.Infrastructure;

namespace GitAssertions.Tests;

/// <summary>
/// Pins <see cref="RunAllOptions.Folders"/>. An owner of a large repository names the folders their team works in, and
/// <see cref="GitAssert.RunAll(RunAllOptions)"/> looks for untracked, unstaged and ignored files only there and directly
/// in the folders above.
/// </summary>
/// <remarks>
/// The tests of what RunAll reports end in a snapshot, and the others are value tests, as in <see cref="RunAllTests"/>.
/// That the limited checks find all there is to find in a folder is tried with random rules and folders in
/// <see cref="WorkingTree.CheckedFoldersManualTests"/>.
/// </remarks>
public sealed class RunAllFoldersTests
{
    private const string OwnFolder = "src/Billing/";

    private const string OwnFile = "src/Billing/Invoice.cs";

    private const string FileOfOthers = "src/Shipping/Parcel.cs";

    private const string SharedFile = "src/Directory.Build.props";

    private const string Edited = $"edited{Lf}";

    // Trigger: Two teams share a repository. In the folder of each, somebody edits a file and adds one. Somebody also
    //          edits src/Directory.Build.props, and adds todo.txt in the root and docs/notes.txt. The owner of
    //          src/Billing/ named that folder.
    // Behavior: The checks report the files in src/Billing/, and those directly in src/ and in the root. The message says
    //           where they looked.
    // Assertion: The snapshot shows src/Billing/New.cs and todo.txt as untracked, src/Billing/Invoice.cs and
    //            src/Directory.Build.props as unstaged, nothing of src/Shipping/ or docs/, and the line with the folder
    //            below the header.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task RunAll_WorkInsideAndOutsideNamedFolder_ReportsInsideAndDirectlyAboveAndPrintsSpecExample()
    {
        // Arrange
        using var repo = CreateSharedRepository();
        repo.AddFile(OwnFile, Edited).AddFile(FileOfOthers, Edited).AddFile(SharedFile, Edited)
            .AddFile("src/Billing/New.cs").AddFile("src/Shipping/New.cs").AddFile("docs/notes.txt").AddFile("todo.txt");

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(new RunAllOptions { Folders = [OwnFolder] });

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: The other team leaves an edited file and a new one in src/Shipping/. The owner named src/Billing, without a
    //          slash at its end and twice, and tests/, and skips one check.
    // Behavior: The run is healthy, and its message still says what it left out, so nobody takes it for a full one.
    // Assertion: The snapshot shows five healthy results, and below "All Git checks passed." the skipped check, then each
    //            folder once with a slash, and the two checks that looked only there.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task RunAll_WorkOnlyOutsideNamedFolders_IsHealthyAndNamesTheFolders()
    {
        // Arrange
        using var repo = CreateSharedRepository();
        repo.AddFile(FileOfOthers, Edited).AddFile("src/Shipping/New.cs");
        var options = new RunAllOptions
        {
            Folders = ["src/Billing", OwnFolder, "tests/"],
            Skip = [GitCheck.NoUntrackedFiles],
        };

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(options);

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: Somebody merges a branch, and src/Shipping/Parcel.cs has a conflict. The owner named src/Billing/.
    // Behavior: A conflict blocks every commit, and so does an unfinished merge, wherever they are. So these two checks
    //           look at the whole repository all the same.
    // Assertion: The snapshot shows NoConflicts failing with src/Shipping/Parcel.cs, and NoOperationInProgress.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task RunAll_ConflictOutsideNamedFolder_StillFails()
    {
        // Arrange
        using var repo = CreateSharedRepository();
        repo.Diverge(
                "feature",
                onFeature: static branch => branch.AddFile(FileOfOthers, $"feature{Lf}").Stage(FileOfOthers),
                onMain: static branch => branch.AddFile(FileOfOthers, $"main{Lf}").Stage(FileOfOthers))
            .Merge("feature");

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(new RunAllOptions { Folders = [OwnFolder] });

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: Three files in build/ are tracked, one of them in build/scripts/, and then a rule ignores build/. The owner
    //          named build/scripts/.
    // Behavior: The ignored folder is one finding, and the commands in the message take all of it. So the message counts
    //           all of it, and not only the named part.
    // Assertion: The snapshot shows all three files, and "build/ (3 files)" in the message.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task RunAll_NamedFolderInsideIgnoredFolder_ReportsTheIgnoredFolderWhole()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("build/icon.png").AddFile("build/out/app.dll").AddFile("build/scripts/pack.ps1")
            .Stage("build/icon.png", "build/out/app.dll", "build/scripts/pack.ps1")
            .AddGitIgnore("build/").Stage(".gitignore")
            .Commit("Add build/ and ignore it");

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(new RunAllOptions { Folders = ["build/scripts/"] });

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: The rule [Bb]in/ ignores every bin/, and the rule !/tools/bin/ brings one back. New files are in two of
    //          its folders. The owner named tools/bin/pack/.
    // Behavior: libgit2 drops the second rule, so the library looks for the files again. It looks only into the named
    //           folder then too, although the whole of tools/bin/ came back.
    // Assertion: The snapshot shows tools/bin/pack/run.ps1, and not tools/bin/sign/run.ps1.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task RunAll_FolderAboveNamedOneBroughtBack_ReportsOnlyTheNamedFolder()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddGitIgnore("[Bb]in/", "!/tools/bin/").Stage(".gitignore")
            .AddFile("tools/bin/pack/run.ps1").AddFile("tools/bin/sign/run.ps1");

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(new RunAllOptions { Folders = ["tools/bin/pack/"] });

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: A web application has the folder app/[id]/, as some frameworks name the page of one record. A new file and
    //          a repository that somebody cloned are in it, and a new file is in app/i/. The owner named app/[id]/.
    // Behavior: The name is taken as it is, and not as the pattern that also means app/i/.
    // Assertion: The snapshot shows app/[id]/lib/ and app/[id]/page.tsx, and not app/i/page.tsx.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task RunAll_NamedFolderWithBracketsInName_ReportsOnlyWhatIsInIt()
    {
        // Arrange
        using var repo = TempRepo.Create();
        repo.AddFile("app/[id]/page.tsx").AddFile("app/i/page.tsx").AddFile("app/[id]/lib/readme.txt");
        await repo.GitAsync("init", "--quiet", "app/[id]/lib");
        await repo.GitAsync("-C", "app/[id]/lib", "add", "readme.txt");
        await repo.GitAsync("-C", "app/[id]/lib", "commit", "--quiet", "--message", "Add readme.txt");

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(new RunAllOptions { Folders = ["app/[id]/"] });

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: An agent deletes src/Billing/ from the disk and does not stage that. The owner named the folder.
    // Behavior: The folder is still in the index, so it is no typing mistake, and its files are reported as deleted.
    // Assertion: The snapshot shows NoUnstagedChanges failing with src/Billing/Invoice.cs as deleted.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task RunAll_NamedFolderDeletedFromDisk_ReportsItsFiles()
    {
        // Arrange
        using var repo = CreateSharedRepository();
        Directory.Delete(Path.Combine(repo.Root, "src", "Billing"), recursive: true);

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(new RunAllOptions { Folders = [OwnFolder] });

        // Assert
        await CheckResultSnapshot.Verify(result);
    }

    // Trigger: An owner names a folder that the repository does not have: with a typing mistake, with the separator of
    //          Windows, from the wrong place, as a file, or as a folder of a repository that is only cloned into this one.
    // Behavior: The checks would look at nothing there and pass, so RunAll refuses. It does so also when it skips every
    //           check that the option limits.
    // Assertion: An ArgumentException whose message quotes the folder, with a slash at its end, and says how to write one.
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData("src/Biling/", "\"src/Biling/\"")]
    [InlineData(@"src\Billing", "\"src\\Billing/\"")]
    [InlineData("Billing/", "\"Billing/\"")]
    [InlineData("/src/Billing/", "\"/src/Billing/\"")]
    [InlineData("./src/Billing/", "\"./src/Billing/\"")]
    [InlineData("src/../src/Billing/", "\"src/../src/Billing/\"")]
    [InlineData("src/Billing./", "\"src/Billing./\"")]
    [InlineData("src/Billing/Invoice.cs", "\"src/Billing/Invoice.cs/\"")]
    [InlineData("cloned/docs/", "\"cloned/docs/\"")]
    [InlineData("", "\"/\"")]
    public async Task RunAll_NamedFolderNotInRepository_ThrowsAndQuotesIt(string folder, string quoted)
    {
        // Arrange
        using var repo = CreateSharedRepository();
        repo.AddFile("cloned/docs/readme.txt");
        await repo.GitAsync("init", "--quiet", "cloned");
        var git = GitAssert.Open(repo.Root);
        var options = new RunAllOptions { Folders = [OwnFolder, folder], Skip = Enum.GetValues<GitCheck>() };

        // Assert
        var message = Should.Throw<ArgumentException>(() => git.RunAll(options)).Message;
        message.ShouldContain(quoted);
        message.ShouldContain("Write the path from the root of the repository, with a / between the names");
    }

    // Trigger: A test author prints how many files the repository tracks, and names one folder of it.
    // Behavior: The number is that of the repository, as the documentation of the property says.
    // Assertion: 5: readme.txt, the shared file, and one file in each of three folders.
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void RunAll_NamedFolder_CountsTheTrackedFilesOfTheWholeRepository()
    {
        // Arrange
        using var repo = CreateSharedRepository();

        // Act
        var result = GitAssert.Open(repo.Root).RunAll(new RunAllOptions { Folders = [OwnFolder] });

        // Assert
        result.TrackedFileCount.ShouldBe(5);
    }

    /// <summary>A clean repository with the folders of two teams, and a file in the folder above that both use.</summary>
    private static TempRepo CreateSharedRepository()
    {
        const string testFile = "tests/InvoiceTests.cs";
        return TempRepo.Create()
            .AddFile(OwnFile).AddFile(FileOfOthers).AddFile(SharedFile).AddFile(testFile)
            .Stage(OwnFile, FileOfOthers, SharedFile, testFile)
            .Commit("Add the folders of two teams");
    }
}
