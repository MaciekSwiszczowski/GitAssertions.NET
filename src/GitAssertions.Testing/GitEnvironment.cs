using System.Globalization;

namespace GitAssertions.Testing;

/// <summary>
/// The environment variables <see cref="GitCli"/> starts git with. They cut git off from the machine's and the user's
/// config, keep it from waiting for a person, and name the author, the committer and the date of the commits it makes.
/// </summary>
internal static class GitEnvironment
{
    /// <summary>
    /// An empty folder for <c>XDG_CONFIG_HOME</c>, made on first use and deleted when the process exits. Empty and never
    /// written to, so every git call, in parallel tests too, can share it.
    /// </summary>
    private static readonly Lazy<string> EmptyConfigHome = new(CreateEmptyConfigHome);

    /// <summary>
    /// The variables for one git call that signs its commits as <paramref name="signature"/> says
    /// (<see cref="Create"/>).
    /// </summary>
    public static IReadOnlyDictionary<string, string?> For(GitSignature signature)
    {
        return Create(InheritedNames(), EmptyConfigHome.Value, signature);
    }

    /// <summary>
    /// The environment variables to set on every git call; a null value removes one.
    /// <list type="bullet">
    /// <item>Every inherited <c>GIT_</c> variable is removed. Inside a git hook, git can set <c>GIT_DIR</c> and
    /// <c>GIT_INDEX_FILE</c>, and they would send the command to the repository the hook runs in instead of the one the
    /// caller names.</item>
    /// <item><c>MSYSTEM</c> is removed too: the real git puts its own folders on PATH only when it is not set
    /// (<see cref="GitProgram.FindAsync"/>).</item>
    /// <item>Then come the isolation and the caller's signature. A variable that was inherited too gets the runner's
    /// value.</item>
    /// </list>
    /// </summary>
    /// <param name="inheritedNames">The names of the variables this process has.</param>
    /// <param name="emptyConfigHome">
    /// An empty folder for <c>XDG_CONFIG_HOME</c>. <c>GIT_CONFIG_GLOBAL</c> does not cover the user's global ignore and
    /// attributes files, <c>git/ignore</c> and <c>git/attributes</c> under <c>$XDG_CONFIG_HOME</c> or under
    /// <c>~/.config</c>, and a global ignore rule changes what <c>git status</c> reports.
    /// </param>
    /// <param name="signature">The author and committer of every commit the call makes, and its date.</param>
    public static IReadOnlyDictionary<string, string?> Create(
        IEnumerable<string> inheritedNames,
        string emptyConfigHome,
        GitSignature signature)
    {
        // Variable names are case-insensitive on Windows, and removing a lower-case git_ variable elsewhere is harmless.
        var environment = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in inheritedNames.Where(
                     static name => name.StartsWith("GIT_", StringComparison.OrdinalIgnoreCase)
                                    || name.Equals("MSYSTEM", StringComparison.OrdinalIgnoreCase)))
        {
            environment[name] = null;
        }

        // Git reads no config but the repository's own: no system config or attributes, and a global config that is the
        // null device, which is always empty.
        environment["GIT_CONFIG_NOSYSTEM"] = "1";
        // Stryker disable once Conditional,String: git on Windows takes both names, and only Windows runs Stryker.
        var nullDevice = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        environment["GIT_CONFIG_GLOBAL"] = nullDevice;
        environment["GIT_ATTR_NOSYSTEM"] = "1";
        environment["XDG_CONFIG_HOME"] = emptyConfigHome;

        // Git never waits for a person: no credential prompt, and no editor, which on Windows can open a window on
        // the user's desktop. The runner's values win and no call can add its own, so no test can edit the todo list
        // of an interactive rebase. That limit is accepted.
        environment["GIT_TERMINAL_PROMPT"] = "0";
        environment["GIT_EDITOR"] = "true";
        environment["GIT_SEQUENCE_EDITOR"] = "true";

        // git status otherwise rewrites the index.
        environment["GIT_OPTIONAL_LOCKS"] = "0";

        // A commit is signed as the caller says, never from the machine's config or clock, so it is the same on every
        // machine. Both dates, because git log sorts by the committer date.
        var date = signature.When.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);
        environment["GIT_AUTHOR_NAME"] = signature.Name;
        environment["GIT_AUTHOR_EMAIL"] = signature.Email;
        environment["GIT_AUTHOR_DATE"] = date;
        environment["GIT_COMMITTER_NAME"] = signature.Name;
        environment["GIT_COMMITTER_EMAIL"] = signature.Email;
        environment["GIT_COMMITTER_DATE"] = date;

        return environment;
    }

    private static IEnumerable<string> InheritedNames()
    {
        return Environment.GetEnvironmentVariables().Keys.Cast<string>();
    }

    private static string CreateEmptyConfigHome()
    {
        var path = Directory.CreateTempSubdirectory("git-config-home-").FullName;
        // Stryker disable once all: it runs when the process exits, after the last test.
        AppDomain.CurrentDomain.ProcessExit += (_, _) => DeleteEmptyFolder(path);
        return path;
    }

    // Runs as the process exits, where an exception would end it with a crash instead of the test result. A folder that
    // cannot be deleted then is empty, so it is left in the temp folder.
    // Stryker disable once all: it runs when the process exits, after the last test.
    private static void DeleteEmptyFolder(string path)
    {
        try
        {
            Directory.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Left behind, empty: see above.
        }
    }
}
