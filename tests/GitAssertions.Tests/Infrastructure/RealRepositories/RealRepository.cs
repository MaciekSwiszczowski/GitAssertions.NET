namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// A public repository on GitHub that <see cref="RealRepositoriesManualTests"/> downloads and runs the checks on.
/// </summary>
/// <param name="Name">Its owner and name, such as <c>serilog/serilog</c>.</param>
/// <param name="Commit">
/// The full SHA of the commit that is read, so that every run reads the same files. A newer one goes in by hand.
/// </param>
/// <param name="Why">What it has that the others have less of.</param>
internal sealed record RealRepository(string Name, string Commit, string Why)
{
    /// <summary>Every repository of the test, small ones first, so that a mistake in the test shows early.</summary>
    public static readonly IReadOnlyList<RealRepository> All =
    [
        new("DapperLib/Dapper", "a0407f36ec3feaeee5619b8aab4db7407646618e", "Small, so a run of it takes seconds."),
        new("serilog/serilog", "f951c20cbccf2154eb09920437bd95e8b37f75c0", "Tracks a source folder that a rule ignores: Sinks/Debug."),
        new("App-vNext/Polly", "63b0c8b820679e060cfa7414ad91a85805643cb9", "An older version of the checks was slow on it."),
        new("dotnet/BenchmarkDotNet", "8905ee695955ec2b6d8417fa2674ea11fc878dc6", "A nested .gitignore brings a folder back that the root one ignores, and libgit2 drops that rule."),
        new("nunit/nunit", "f50d4ab28ec4236e0891815af27178e8f305fb53", "Tracks one file that a rule ignores."),
        new("xunit/xunit", "66860da79f4ce2c1392e8cd6216e75e5de7d307f", "Tracks one file that a rule ignores."),
        new("jellyfin/jellyfin", "8d9b2e8f7a75476ef4a9830960d8a38991f7144a", "A .NET application, where the others are mostly libraries."),
        new("PowerShell/PowerShell", "6460b241f9291c850a0df92000b3544191739748", "Tracks 20 files that a rule ignores."),
        new("git/git", "b8df996a24bc06948c56486b388fbc1434fcb18b", "Written in C, by the people who write the ignore rules."),
        new("rails/rails", "e74ea732ce703f13c54667a8408c4674448e9d12", "Ruby. Tracks .keep files in folders that a rule ignores."),
        new("python/cpython", "804bc649354ba0f329cfe0eaf5ce9fe8ac24fcd7", "C and Python."),
        new("ansible/ansible", "c27ae0968dfa143a908519e396b89db35d1a12bd", "Python. Tracks test data that a rule ignores."),
        new("dotnet/efcore", "3ee9c3f6a895da5e9888d8c44b5710d9d2761f9e", "Tracks three files that a rule ignores."),
        new("facebook/react", "599f5cd016e136d27f191af4312be13d20284397", "JavaScript."),
        new("libgit2/libgit2", "7d179f79d6aeb2bbde6177151aec5dbf4636a130", "Its test data is repositories, with file names chosen to be difficult."),
        new("golang/go", "d8a24c1c9c551029d7e96bede05c9824b3d5a9aa", "Go. Tracks compiled files that a rule ignores."),
        new("dotnet/aspnetcore", "cfa15ad4f7d9ce2d4c8c58b387c36ea5e10ba7a6", "Tracks 20 files that a rule ignores, .gitignore files among them."),
        new("microsoft/vscode", "ad79150669ec7bdb26575cddb46783b9c3595d87", "TypeScript, more than 20,000 files."),
        new("kubernetes/kubernetes", "61b3841fb8dc311affbbc448a5a98760ee44a363", "Go, more than 30,000 files."),
        new("dotnet/roslyn", "3d56c95bad984d562e02812340f7f0b9c7d11723", "35,000 files, 55 of which a rule ignores."),
        new("dotnet/runtime", "5e71779b0bd6c7685e0af97f317718dc17684361", "The largest .NET repository here."),
    ];

    /// <summary>The name of its folder on disk, such as <c>serilog-serilog</c>.</summary>
    public string FolderName => Name.Replace('/', '-');
}
