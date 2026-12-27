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
}
