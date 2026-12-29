namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// One commit of a <see cref="RealRepository"/> on disk, downloaded without its history. It stays there after the test,
/// so the next run needs no network. The test changes its files on purpose, and <see cref="ResetAsync"/> brings the
/// commit back.
/// </summary>
internal sealed class RealClone
{
    /// <summary>
    /// Set in the config of every clone this class makes. Only a folder that has it is ever reset, because a reset
    /// deletes whatever is not in the commit, and a person may name a folder with work of their own in it.
    /// </summary>
    private const string Marker = "gitassertions.realrepository";

    /// <summary>
    /// In front of every command. With these, git never looks for a repository in the folders above, so a broken clone
    /// cannot make it reset another repository.
    /// </summary>
    private static readonly string[] OnlyHere = ["--git-dir=.git", "--work-tree=."];

    /// <summary>With this, git reads <c>[id].txt</c> as a name and not as a pattern.</summary>
    private const string NamesOnly = "--literal-pathspecs";

    /// <summary>Room for the download of a large repository. It only ends a hang.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(20);

    private readonly CancellationToken _cancellation;

    private RealClone(string root, CancellationToken cancellation)
    {
        Root = root;
        _cancellation = cancellation;
    }

    /// <summary>The root folder of the clone, the one that contains <c>.git</c>.</summary>
    public string Root { get; }

    /// <summary>
    /// The clone of <paramref name="repository"/> in <paramref name="folder"/>, at its commit and with no changes. It is
    /// downloaded when it is not there yet. Nothing in it is built or run.
    /// </summary>
    public static async Task<RealClone> OpenAsync(
        string folder,
        RealRepository repository,
        CancellationToken cancellation)
    {
        var root = Path.Combine(folder, repository.FolderName);
        var clone = new RealClone(root, cancellation);
        if (!Directory.Exists(root))
        {
            Directory.CreateDirectory(root);
            await GitCli.RunAsync(root, ["init", "--quiet"], TempRepo.GitCliSignature, cancellation);
            await clone.GitAsync("config", Marker, "true");

            // Most people on Windows have the first, and the tests hide the machine's own config. Some paths here are
            // longer than Windows allows without the second.
            await clone.GitAsync("config", "core.autocrlf", OperatingSystem.IsWindows() ? "true" : "false");
            await clone.GitAsync("config", "core.longpaths", "true");
        }

        var configFile = Path.Combine(root, ".git", "config");
        var config = File.Exists(configFile) ? await File.ReadAllTextAsync(configFile, cancellation) : string.Empty;
        if (!config.Contains("[gitassertions]", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"{root} was not made by this test, or its first run was stopped at once, so it is not touched. Delete "
                + $"it, or name another folder in {RealRepositoriesSettings.FolderVariable}.");
        }

        // A run that was stopped can leave the lock of a git process that is gone.
        File.Delete(Path.Combine(root, ".git", "index.lock"));

        var hasCommit = await clone.TryGitAsync("cat-file", "-e", $"{repository.Commit}^{{commit}}");
        if (hasCommit.ExitCode != 0)
        {
            await clone.GitAsync(
                "fetch", "--quiet", "--depth", "1", $"https://github.com/{repository.Name}", repository.Commit);
        }

        await clone.GitAsync("checkout", "--quiet", "--force", "--detach", repository.Commit);
        await clone.ResetAsync();
        return clone;
    }

    /// <summary>Brings the files of the commit back, and deletes every other file, ignored ones too.</summary>
    public async Task ResetAsync()
    {
        await GitAsync("reset", "--quiet", "--hard");
        await GitAsync("clean", "-ffdxq");
    }

    /// <summary>Runs git in the clone and returns what it printed. A failure of git throws.</summary>
    public Task<string> GitAsync(params string[] arguments)
    {
        return GitCli.RunAsync(
            Root, [.. OnlyHere, NamesOnly, .. arguments], TempRepo.GitCliSignature, Timeout, _cancellation);
    }

    /// <summary>Runs git in the clone and returns the paths it printed, for a command with <c>-z</c>.</summary>
    public async Task<string[]> PathsAsync(params string[] arguments)
    {
        var output = await GitAsync(arguments);
        return output.Split('\0', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>
    /// Runs git in the clone, where a failure is an answer too and does not throw. It is for commands that read names
    /// as names anyway: <c>git check-ignore</c> refuses <see cref="NamesOnly"/>.
    /// </summary>
    public Task<GitRun> TryGitAsync(params string[] arguments)
    {
        var line = new CliWrap.Builders.ArgumentsBuilder().Add([.. OnlyHere, .. arguments]).Build();
        return GitCli.RunLineAsync(Root, line, TempRepo.GitCliSignature, _cancellation);
    }

    /// <summary>The full path on this system of a path as git writes it, with <c>/</c>.</summary>
    public string FullPath(string path)
    {
        return Path.Combine(Root, path.Replace('/', Path.DirectorySeparatorChar));
    }
}
