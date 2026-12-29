namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>A path about which a check of this library and git say something different.</summary>
/// <param name="Rule">The check, such as <c>NoUntrackedFiles</c>.</param>
/// <param name="Path">The path, or an empty text when a check fails without naming a file.</param>
/// <param name="ReportedByGit">True when only git reports the path, and false when only the check does.</param>
internal sealed record AnswerDifference(string Rule, string Path, bool ReportedByGit)
{
    /// <summary>The line for the report, such as <c>NoUntrackedFiles: only git reports bin/new.txt</c>.</summary>
    public override string ToString()
    {
        return $"{Rule}: only {(ReportedByGit ? "git" : "the check")} reports {(Path.Length == 0 ? "a problem" : Path)}";
    }
}
