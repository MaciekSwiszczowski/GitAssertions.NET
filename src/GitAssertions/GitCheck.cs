namespace GitAssertions;

/// <summary>
/// Names a check, for example to leave it out of <see cref="GitAssert.RunAll(RunAllOptions)"/>. Each member has the
/// name of the check's method on <see cref="GitAssert"/>, which says what the check looks for.
/// </summary>
public enum GitCheck
{
    // Add a new member at the end. A member is compiled into the caller's code as its number, so one added in the
    // middle would make a test project that was not rebuilt skip a different check.

    /// <summary>The check <see cref="GitAssert.NoUntrackedFiles"/>.</summary>
    NoUntrackedFiles,

    /// <summary>The check <see cref="GitAssert.NoUnstagedChanges"/>.</summary>
    NoUnstagedChanges,

    /// <summary>The check <see cref="GitAssert.NoConflicts"/>.</summary>
    NoConflicts,

    /// <summary>The check <see cref="GitAssert.NoOperationInProgress"/>.</summary>
    NoOperationInProgress,

    /// <summary>The check <see cref="GitAssert.NoTrackedIgnoredFiles"/>.</summary>
    NoTrackedIgnoredFiles,

    /// <summary>The check <see cref="GitAssert.NoNameClashes"/>.</summary>
    NoNameClashes,
}
