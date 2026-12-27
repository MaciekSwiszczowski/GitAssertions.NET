namespace GitAssertions;

/// <summary>
/// What <see cref="GitAssert.RunAll(RunAllOptions)"/> does differently from <see cref="GitAssert.RunAll()"/>. With no
/// property set, both do the same.
/// </summary>
public sealed class RunAllOptions
{
    /// <summary>
    /// The checks to leave out, such as <c>[GitCheck.NoConflicts]</c>. Empty by default, so every check runs. The order
    /// does not matter, and a check listed twice is left out once.
    /// </summary>
    public IReadOnlyCollection<GitCheck> Skip { get; init; } = [];

    /// <summary>
    /// The paths that Git must go on ignoring, relative to the repository root, such as <c>["secrets/", ".env"]</c>.
    /// Empty by default. When it lists any, one more check runs before the others, and fails for each path that Git
    /// does not ignore, because its rule was removed from <c>.gitignore</c> or a <c>!</c> rule brings it back.
    /// <list type="bullet">
    /// <item>A path does not have to exist, so the check works on a build machine too.</item>
    /// <item>End a folder with a slash. Without it, a folder that is not on disk is taken for a file, which a rule such
    /// as <c>secrets/</c> does not match.</item>
    /// <item>A folder passes when Git ignores a new file in it, whatever its name. With <c>secrets/*</c>, a rule such as
    /// <c>!secrets/key.txt</c> brings that one file back and the folder still passes. So list the file too, or ignore
    /// the whole folder with <c>secrets/</c>, where Git lets no rule bring a file back.</item>
    /// <item><see cref="Skip"/> does not leave this check out.</item>
    /// </list>
    /// </summary>
    public IReadOnlyCollection<string> MustBeIgnored { get; init; } = [];
}
