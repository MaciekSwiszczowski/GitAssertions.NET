namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// Tells a mistake of the library that is known and not fixed yet from a new one.
/// <see cref="RealRepositoriesManualTests"/> counts the known ones and does not fail for them, so that a new one is not
/// overlooked among them.
/// </summary>
internal static class KnownDifference
{
    /// <summary>
    /// Known defect: a folder took the place of a tracked file, and a rule ignores only folders of that name. Git then
    /// lists the file as tracked and ignored, and NoTrackedIgnoredFiles does not. Whoever fixes it deletes this class.
    /// </summary>
    /// <param name="difference">What the check and git disagree about.</param>
    /// <param name="changes">The changes that were made in the clone.</param>
    public static bool Explains(AnswerDifference difference, IEnumerable<RepositoryChange> changes)
    {
        return difference is { Rule: nameof(GitAssert.NoTrackedIgnoredFiles), ReportedByGit: true }
            && changes.Any(change => change.PutsFolderAt(difference.Path));
    }
}
