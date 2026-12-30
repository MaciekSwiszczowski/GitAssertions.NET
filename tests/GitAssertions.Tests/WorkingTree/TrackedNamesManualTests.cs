using CsCheck;

using GitAssertions.WorkingTree;

namespace GitAssertions.Tests.WorkingTree;

/// <summary>
/// Compares the two ways in which <see cref="TrackedNames"/> looks for names that differ only in letter case. The check
/// NoNameClashes asks the quick one first, <see cref="TrackedNames.HaveClash"/>, and the thorough one,
/// <see cref="TrackedNames.FindClashes"/>, only when the quick one says that there is a clash. So a clash that the quick
/// one overlooks is never reported.
/// </summary>
/// <remarks>
/// It is explicit, as every property test is, so CI and a plain <c>dotnet test</c> never run it. README (Build) says how
/// to run it, after a change to how the check finds such names.
/// </remarks>
public sealed class TrackedNamesManualTests
{
    /// <summary>
    /// Any path of up to three names. There are few names to choose from, so that the paths of a list often meet in one
    /// folder, in the same letter case or in another.
    /// </summary>
    private static readonly Gen<GitPath> AnyPath =
        Gen.OneOf("a", "b", "A", "é", "É").Array[1, 3].Select(static names => new GitPath(string.Join('/', names)));

    // Trigger: A repository tracks any files, and some names may differ only in letter case, in one folder or in several.
    // Behavior: The quick look finds a clash exactly when the thorough one does.
    // Assertion: The two agree on 10,000 random lists of paths. A failure prints the shortest list found on which they
    //            differ.
    [Fact(Explicit = true)]
    public void HaveClash_AnyTrackedPaths_AgreesWithFindClashes()
    {
        // Assert
        AnyPath.Array[1, 8].Sample(
            static paths => TrackedNames.HaveClash(paths).ShouldBe(new TrackedNames(paths).FindClashes().Any()),
            iter: 10_000,
            threads: 1);
    }
}
