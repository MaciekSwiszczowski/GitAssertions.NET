using System.Globalization;
using System.Text;

namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// Prints a result as the text of a verified file, the <c>.verified.txt</c> file that a snapshot test compares it with
/// (<see cref="CheckResultSnapshot"/>). The result is a <see cref="CheckResult"/>, a <see cref="RunAllResult"/>, or
/// git's own answers above a script's result. A change here changes every verified file of that kind.
/// </summary>
internal static class SnapshotText
{
    /// <summary>
    /// The line that ends git's block in a script's snapshot, above the RunAll result. No command and no RunAll line
    /// starts with it.
    /// </summary>
    private const string GitBlockEnd = "---";

    /// <summary>
    /// Each answer is its command on a line ending in a colon, then each line git printed, exactly as printed and
    /// indented by two spaces. A command that printed nothing is its line alone. After the last answer comes a line of
    /// <see cref="GitBlockEnd"/>. Without it, a last command that printed nothing would read as the first line of the
    /// RunAll result below it: <c>git ls-files -i -c --exclude-standard: IsHealthy: False</c>.
    /// </summary>
    public static string Render(IReadOnlyList<GitAnswer> gitAnswers)
    {
        var text = new StringBuilder();
        foreach (var answer in gitAnswers)
        {
            text.Append(CultureInfo.InvariantCulture, $"{answer.Command}:{Lf}");
            using var lines = new StringReader(answer.Output);
            while (lines.ReadLine() is { } line)
            {
                text.Append(CultureInfo.InvariantCulture, $"  {line}{Lf}");
            }
        }

        return text.Append(GitBlockEnd).Append(Lf).ToString();
    }

    /// <summary>
    /// Every public property of the result, with the message last and exactly as it prints. The file count is part
    /// of the heading, so an empty list reads "Files (0):" and cannot be mistaken for a missing one.
    /// </summary>
    public static string Render(CheckResult result)
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"Rule: {result.Rule}{Lf}");
        text.Append(CultureInfo.InvariantCulture, $"IsHealthy: {result.IsHealthy}{Lf}");
        text.Append(CultureInfo.InvariantCulture, $"Files ({result.Files.Count}):{Lf}");
        foreach (var file in result.Files)
        {
            text.Append(CultureInfo.InvariantCulture, $"  {file}{Lf}");
        }

        text.Append($"Message:{Lf}").Append(result.Message);
        return text.ToString();
    }

    /// <summary>
    /// Every public property of the result but two: <see cref="RunAllResult.TrackedFileCount"/>, because repositories of
    /// different sizes share the healthy snapshot, and <see cref="RunAllResult.Duration"/>, which is never the same
    /// twice. Each check result is one line, its files below it; its own message is left out, because the check's own
    /// tests pin it and the RunAll message repeats every failing one. The failures list only the rules, because each is
    /// one of the results above. The message comes last, exactly as it prints. Every count is in its heading, so an
    /// empty list reads "Failures (0):" and cannot be mistaken for a missing one.
    /// </summary>
    public static string Render(RunAllResult result)
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"IsHealthy: {result.IsHealthy}{Lf}");
        text.Append(CultureInfo.InvariantCulture, $"Results ({result.Results.Count}):{Lf}");
        foreach (var check in result.Results)
        {
            text.Append(
                CultureInfo.InvariantCulture,
                $"  {check.Rule}: IsHealthy {check.IsHealthy}, Files ({check.Files.Count}):{Lf}");
            foreach (var file in check.Files)
            {
                text.Append(CultureInfo.InvariantCulture, $"    {file}{Lf}");
            }
        }

        text.Append(CultureInfo.InvariantCulture, $"Failures ({result.Failures.Count}):{Lf}");
        foreach (var failure in result.Failures)
        {
            text.Append(CultureInfo.InvariantCulture, $"  {failure.Rule}{Lf}");
        }

        text.Append($"Message:{Lf}").Append(result.Message);
        return text.ToString();
    }
}
