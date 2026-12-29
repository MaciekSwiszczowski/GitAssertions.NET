namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// The files of the small repository in which the random tests of ignore rules try their rules: a fixed tree of tracked,
/// untracked and deleted files, with a <c>.gitignore</c> file in six of its folders. A test writes the tree once, and
/// then one <see cref="IgnoreRuleSet"/> after the other into those six files.
/// </summary>
/// <remarks>
/// The names are chosen for what they can break: <c>BIN</c> meets <c>bin</c> only where Git ignores case, <c>[id]</c> is
/// a wildcard unless it is escaped, and <c>(app)/.gitignore</c> sorts before the <c>.gitignore</c> of its parent folder,
/// although it must win over it.
/// </remarks>
internal static class IgnoreRulesTree
{
    /// <summary>Every folder, the root first. Each holds all of the <see cref="Files"/>.</summary>
    public static readonly string[] Folders =
    [
        "", "bin/", "lib/", "src/", "src/bin/", "src/bin/keep/", "src/keep/", "src/(app)/", "src/(app)/bin/", "src/[id]/",
        "src/[id]/bin/", "tools/", "tools/BIN/", "tools/BIN/sub/",
    ];

    public static readonly string[] Files = ["a.txt", "keep.log", "README"];

    /// <summary>The path of every file but the <c>.gitignore</c> files, tracked or not, deleted or not.</summary>
    public static readonly string[] FilePaths =
        [.. Folders.SelectMany(static folder => Files.Select(file => folder + file))];

    /// <summary>The folders with a <c>.gitignore</c> file.</summary>
    public static readonly string[] FoldersWithRules =
        ["", "src/", "src/(app)/", "src/[id]/", "src/bin/", "tools/"];

    private static readonly string[] Untracked =
        ["src/bin/keep", "src/(app)/bin", "src/[id]/a.txt", "src/keep.log", "tools/BIN/sub", "bin/README", "lib/a.txt"];

    private static readonly string[] Deleted = ["src/keep/README", "src/[id]/bin/README", "lib/keep.log"];

    /// <summary>
    /// Writes the tree into a new repository, every <c>.gitignore</c> tracked and empty, and leaves some files untracked
    /// and some tracked ones deleted.
    /// </summary>
    public static async Task WriteToAsync(TempRepo repo)
    {
        foreach (var path in FilePaths)
        {
            repo.AddFile(path);
        }

        foreach (var folder in FoldersWithRules)
        {
            repo.AddFile($"{folder}.gitignore", string.Empty);
        }

        await repo.GitAsync("add", "--all");

        // Without --literal-pathspecs, git takes [id] for a wildcard here too: https://git-scm.com/docs/git
        await repo.GitAsync(["--literal-pathspecs", "rm", "-r", "--quiet", "--cached", "--", .. Untracked]);
        foreach (var path in Deleted)
        {
            repo.Delete(path);
        }
    }
}
