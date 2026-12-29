using System.Globalization;

namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// What the person who starts <see cref="RealRepositoriesManualTests"/> decides, in environment variables: where the
/// downloads go, and how many random changes are tried.
/// </summary>
/// <param name="Folder">The folder for the clones and the reports.</param>
/// <param name="Seeds">
/// The seeds of the random changes. Each makes its own 50 changes in every repository, the same ones in every run.
/// </param>
internal sealed record RealRepositoriesSettings(string Folder, IReadOnlyList<int> Seeds)
{
    /// <summary>
    /// Names the folder. There is no default, because the downloads take several GB, and the temp folder may be on a
    /// small drive.
    /// </summary>
    public const string FolderVariable = "GITASSERTIONS_REAL_REPOSITORIES";

    /// <summary>The first and the last seed, such as <c>4-30</c>. Without it, seeds 1 to 3 are tried.</summary>
    public const string SeedsVariable = "GITASSERTIONS_REAL_REPOSITORIES_SEEDS";

    private const string DefaultSeeds = "1-3";

    /// <summary>Reads both variables, and throws when the folder is not named or the seeds cannot be read.</summary>
    public static RealRepositoriesSettings Read()
    {
        var folder = Environment.GetEnvironmentVariable(FolderVariable);
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            throw new InvalidOperationException(
                $"Set {FolderVariable} to an existing folder on a drive with 20 GB free. The repositories are "
                + "downloaded into it and stay there.");
        }

        var text = Environment.GetEnvironmentVariable(SeedsVariable) ?? DefaultSeeds;
        var ends = text.Split('-');
        if (ends.Length != 2
            || !int.TryParse(ends[0], NumberStyles.None, CultureInfo.InvariantCulture, out var first)
            || !int.TryParse(ends[1], NumberStyles.None, CultureInfo.InvariantCulture, out var last)
            || last < first)
        {
            throw new InvalidOperationException(
                $"{SeedsVariable} is \"{text}\". Write the first and the last seed, such as {DefaultSeeds}.");
        }

        return new RealRepositoriesSettings(Path.GetFullPath(folder), [.. Enumerable.Range(first, last - first + 1)]);
    }
}
