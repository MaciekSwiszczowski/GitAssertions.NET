namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// Generates the repositories speed is measured on, from 200 tracked files to 100,000: too many for
/// <see cref="TempRepo"/>, whose scenarios are a handful of files. Shared with GitAssertions.Benchmarks, which links
/// this file, so the performance test and the benchmarks measure repositories of one shape.
/// </summary>
/// <remarks>
/// The tracked files lie three folder levels deep and all hold the same line, so git stores one blob. The root has a
/// <c>.gitignore</c> with the usual rules, and so has every folder of the second level. Everything is committed and
/// nothing is ignored or changed: a healthy repository, the common case. It is built with real git, so its index is as
/// git writes it, and git runs cut off from the machine's config (<see cref="GitCli"/>).
/// </remarks>
internal static class GeneratedRepository
{
    /// <summary>The one line every tracked file holds.</summary>
    public const string Line = $"content{LineBreak.Lf}";

    /// <summary>The names of the tracked files, the <c>.gitignore</c> files left out.</summary>
    public const string FilePattern = "file-*.cs";

    private const string RootIgnoreRules =
        $"bin/{LineBreak.Lf}obj/{LineBreak.Lf}*.user{LineBreak.Lf}node_modules/{LineBreak.Lf}";

    private const string UsualNestedIgnoreRules = $"*.log{LineBreak.Lf}";

    /// <summary>
    /// For each git command. <c>git add</c> reads 100,000 files, which takes far longer than the 15 s
    /// <see cref="GitCli"/> gives a command by default, and longest while an antivirus scans files just written.
    /// </summary>
    private static readonly TimeSpan GitTimeout = TimeSpan.FromMinutes(10);

    private static readonly GitSignature Signature = new(
        "GitAssertions Tests", "tests@gitassertions.invalid", new DateTimeOffset(2020, 1, 1, 12, 0, 0, TimeSpan.Zero));

    /// <summary>
    /// Generates a repository of <paramref name="foldersPerLevel"/>³ × <paramref name="filesPerFolder"/> tracked files,
    /// and the <c>.gitignore</c> files: one in the root and <paramref name="foldersPerLevel"/>² below it.
    /// </summary>
    /// <param name="root">The folder of the repository. It is created, and the caller deletes it.</param>
    /// <param name="foldersPerLevel">How many folders the root and each folder of the first two levels hold.</param>
    /// <param name="filesPerFolder">How many tracked files each folder of the third level holds.</param>
    /// <param name="cancellation">Ends the running git command.</param>
    /// <param name="nestedIgnoreRules">What each <c>.gitignore</c> below the root holds.</param>
    public static async Task CreateAsync(
        string root,
        int foldersPerLevel,
        int filesPerFolder,
        CancellationToken cancellation,
        string nestedIgnoreRules = UsualNestedIgnoreRules)
    {
        WriteFiles(root, foldersPerLevel, filesPerFolder, nestedIgnoreRules);

        await GitCli.RunAsync(root, ["init", "--quiet"], Signature, GitTimeout, cancellation).ConfigureAwait(false);
        await GitCli.RunAsync(root, ["add", "-A"], Signature, GitTimeout, cancellation).ConfigureAwait(false);
        await GitCli.RunAsync(root, ["commit", "--quiet", "-m", "Generated files"], Signature, GitTimeout, cancellation)
            .ConfigureAwait(false);
    }

    private static void WriteFiles(string root, int foldersPerLevel, int filesPerFolder, string nestedIgnoreRules)
    {
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, ".gitignore"), RootIgnoreRules);

        // One second-level folder per step, on every core: one file after another, 100,000 files take minutes.
        Parallel.For(0, foldersPerLevel * foldersPerLevel, index =>
        {
            var secondLevel = Path.Combine(
                root, $"folder-{index / foldersPerLevel}", $"folder-{index % foldersPerLevel}");
            Directory.CreateDirectory(secondLevel);
            File.WriteAllText(Path.Combine(secondLevel, ".gitignore"), nestedIgnoreRules);

            for (var folder = 0; folder < foldersPerLevel; folder++)
            {
                var thirdLevel = Path.Combine(secondLevel, $"folder-{folder}");
                Directory.CreateDirectory(thirdLevel);
                for (var file = 0; file < filesPerFolder; file++)
                {
                    File.WriteAllText(Path.Combine(thirdLevel, $"file-{file}.cs"), Line);
                }
            }
        });
    }
}
