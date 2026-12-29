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

    /// <summary>
    /// The folders to check, relative to the repository root, such as <c>["src/Billing/", "tests/Billing/"]</c>. Empty
    /// by default, which means the whole repository. For a large repository, where the checks then answer sooner, or one
    /// that is shared with other teams, whose files are then left out.
    /// <list type="bullet">
    /// <item>It limits <see cref="GitAssert.NoUntrackedFiles"/>, <see cref="GitAssert.NoUnstagedChanges"/> and
    /// <see cref="GitAssert.NoTrackedIgnoredFiles"/>. The other checks still look at the whole repository: a conflict, for
    /// example, blocks every commit, wherever it is.</item>
    /// <item>The files directly in a folder above a named one are checked too: with <c>src/Billing/</c>, those in
    /// <c>src/</c> and in the root, but not those in <c>src/Shipping/</c>.</item>
    /// <item>The rules in the <c>.gitignore</c> files above a named folder count in it, as they do in Git.</item>
    /// <item>Write each path with <c>/</c> between the names, on Windows too. A folder that is neither on disk nor in the
    /// index is an error, because with a typing mistake the checks would look at nothing, and pass.</item>
    /// </list>
    /// </summary>
    public IReadOnlyCollection<string> Folders { get; init; } = [];
}
