using LibGit2Sharp;

namespace GitAssertions.IgnoreRules;

/// <summary>
/// Finds the files with ignore rules that are not in the working tree: <c>.git/info/exclude</c>, with the rules one
/// person has for one repository, and the global file, with those they have for all of them. libgit2 reads both by
/// itself. <see cref="PossibleIgnoreRules"/> has to read them too, because it must not miss a rule.
/// </summary>
internal static class OutsideIgnoreFiles
{
    /// <summary>
    /// The path of <c>info/exclude</c>. A linked worktree, which <c>git worktree add</c> makes, has a folder with Git
    /// data of its own, and shares this file with the main one.
    /// </summary>
    public static string InfoExclude(Repository repository)
    {
        // The file names the shared folder, mostly as "../..": https://git-scm.com/docs/gitrepository-layout
        var gitFolder = repository.Info.Path;
        var link = Path.Combine(gitFolder, "commondir");
        var sharedFolder = File.Exists(link) ? Path.Combine(gitFolder, File.ReadAllText(link).Trim()) : gitFolder;
        return Path.Combine(sharedFolder, "info", "exclude");
    }

    /// <summary>
    /// Every path where the global file may be: the one that <c>core.excludesFile</c> names, or <c>ignore</c> in the
    /// folders for a user's Git settings. libgit2 takes the first that exists, and does not say which.
    /// </summary>
    public static IEnumerable<string> GlobalCandidates(Repository repository)
    {
        var setting = repository.Config.Get<string>("core.excludesFile")?.Value;
        if (setting is null)
        {
            return GlobalSettings.GetConfigSearchPaths(ConfigurationLevel.Xdg)
                .Where(static folder => folder.Length > 0)
                .Select(static folder => Path.Combine(folder, "ignore"));
        }

        return setting.StartsWith("~/", StringComparison.Ordinal)
            ? HomeFolders().Select(home => Path.Combine(home, setting[2..]))
            : [setting];
    }

    /// <summary>The folders that libgit2 may take for the user's own, by the environment variables it reads.</summary>
    private static IEnumerable<string> HomeFolders()
    {
        string?[] folders =
        [
            Environment.GetEnvironmentVariable("HOME"),
            Environment.GetEnvironmentVariable("HOMEDRIVE") + Environment.GetEnvironmentVariable("HOMEPATH"),
            Environment.GetEnvironmentVariable("USERPROFILE"),
        ];
        return folders.OfType<string>().Where(static folder => folder.Length > 0);
    }
}
