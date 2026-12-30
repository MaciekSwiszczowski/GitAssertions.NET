using GitAssertions.IgnoreRules;
using GitAssertions.Tests.Infrastructure;

using LibGit2Sharp;

namespace GitAssertions.Tests.IgnoreRules;

/// <summary>
/// Pins where <see cref="OutsideIgnoreFiles"/> looks for the global ignore file, the one with a person's rules for all
/// their repositories. It has to look wherever libgit2 may find it, because the check NoTrackedIgnoredFiles would
/// overlook the rules of a file that is missing here.
/// </summary>
/// <remarks>
/// The places depend on settings of the whole process, which the tests change. So the class joins
/// <see cref="NonParallelCollectionForProcessSettingsTests"/> to run alone, and puts the settings back in
/// <see cref="Dispose"/>.
/// </remarks>
[Collection(NonParallelCollectionForProcessSettingsTests.Name)]
public sealed class OutsideIgnoreFilesTests : IDisposable
{
    private static readonly string[] HomeVariables = ["HOME", "HOMEDRIVE", "HOMEPATH", "USERPROFILE"];

    private readonly string?[] _originalHomes = [.. HomeVariables.Select(Environment.GetEnvironmentVariable)];

    // Trigger: A developer's git config says core.excludesFile = ~/my-ignores, and the environment names their home
    //          folder in one of three ways, or not at all.
    // Behavior: The file is looked for in every folder that ~ may stand for. A variable that is not set names none.
    // Assertion: The paths in each row, in the order HOME, HOMEDRIVE with HOMEPATH, USERPROFILE.
    // https://git-scm.com/docs/git-config#Documentation/git-config.txt-pathname
    [Theory(Timeout = TestTimeouts.DefaultMilliseconds)]
    [InlineData("/home", "/drive", "/path", "/profile", new[] { "/home", "/drive/path", "/profile" })]
    [InlineData(null, null, null, "/profile", new[] { "/profile" })]
    [InlineData(null, null, null, null, new string[0])]
    public void GlobalCandidates_SettingStartsInHomeFolder_AreInEveryHomeFolder(
        string? home, string? homeDrive, string? homePath, string? userProfile, string[] folders)
    {
        // Arrange
        using var repo = TempRepo.CreateUnborn();
        repo.Repo.Config.Set("core.excludesFile", "~/my-ignores");
        SetHomes([home, homeDrive, homePath, userProfile]);

        // Act
        var candidates = OutsideIgnoreFiles.GlobalCandidates(repo.Repo).ToArray();

        // Assert
        candidates.ShouldBe(folders.Select(static folder => Path.Combine(folder, "my-ignores")));
    }

    // Trigger: A developer keeps global rules in ~/.config/git/ignore, and no setting names the file.
    // Behavior: The file is looked for in the folder that libgit2 has for a user's Git settings.
    // Assertion: One path, the file "ignore" in that folder.
    // https://git-scm.com/docs/gitignore
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public void GlobalCandidates_NoSetting_IsIgnoreInTheSettingsFolder()
    {
        // Arrange
        const string settingsFolder = "/settings/git";
        using var repo = TempRepo.CreateUnborn();
        GlobalSettings.SetConfigSearchPaths(ConfigurationLevel.Xdg, settingsFolder);

        // Act
        var candidates = OutsideIgnoreFiles.GlobalCandidates(repo.Repo).ToArray();

        // Assert
        candidates.ShouldBe([Path.Combine(settingsFolder, "ignore")]);
    }

    /// <summary>Puts the settings back, whatever the test did. No test here has a search path for libgit2.</summary>
    public void Dispose()
    {
        SetHomes(_originalHomes);
        GlobalSettings.SetConfigSearchPaths(ConfigurationLevel.Xdg, []);
    }

    private static void SetHomes(string?[] values)
    {
        foreach (var (variable, value) in HomeVariables.Zip(values))
        {
            Environment.SetEnvironmentVariable(variable, value);
        }
    }
}
