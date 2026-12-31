using System.Reflection;
using System.Text.RegularExpressions;

using GitAssertions.Tests;

namespace GitAssertions.Architecture.Tests;

/// <summary>
/// Fails when a workaround and its test do not name each other. A workaround is code in <c>src</c> that is here only
/// because a library gives a wrong answer, or lacks something. Its comment starts with <c>Workaround</c> and the name of
/// a test in parentheses. That test is in <c>tests/GitAssertions.Tests/WorkaroundTests.cs</c>, and fails when a new
/// version of the library is right.
/// <para>
/// Without the test nobody learns that the code can go. Without the comment nobody finds the code.
/// </para>
/// </summary>
/// <remarks>
/// A workaround for a library that is too slow has a benchmark instead, and its comment starts with
/// <c>Workaround for speed</c>. No test can tell when it may go, so this rule leaves it out.
/// </remarks>
public sealed partial class WorkaroundCommentTests
{
    private const int RegexTimeoutMilliseconds = 1_000;

    private static readonly string RepositoryRoot = typeof(WorkaroundCommentTests).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(static attribute => string.Equals(attribute.Key, "RepositoryRoot", StringComparison.Ordinal))
        .Value!;

    // The word by itself, so not the end of a class name. Without a test behind it, the name is empty.
    [GeneratedRegex(
        @"\bWorkaround\b(?! for speed \()( \((?<test>\w+)\):)?",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        RegexTimeoutMilliseconds)]
    private static partial Regex WorkaroundComment { get; }

    [GeneratedRegex(
        @"^    public (void|async Task) (?<test>\w+)\(",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture | RegexOptions.Multiline,
        RegexTimeoutMilliseconds)]
    private static partial Regex Test { get; }

    // Trigger: Someone adds a workaround without a test, renames a test, or deletes a workaround and leaves its test.
    // Behavior: Every comment names a test that is there, and every test has the code that it is about.
    // Assertion: The names in the comments are the names of the tests. A comment that names none counts as "".
    [Fact(Timeout = TestTimeouts.DefaultMilliseconds)]
    public async Task Workarounds_CommentsInSource_NameTheTestsOfWorkaroundTests()
    {
        // Arrange
        var cancellation = TestContext.Current.CancellationToken;
        var tests = NamesIn(
            Test,
            await File.ReadAllTextAsync(
                Path.Combine(RepositoryRoot, "tests", "GitAssertions.Tests", "WorkaroundTests.cs"), cancellation));

        // Act
        List<string> named = [];
        foreach (var file in Directory.EnumerateFiles(
                     Path.Combine(RepositoryRoot, "src"), "*.cs", SearchOption.AllDirectories))
        {
            named.AddRange(NamesIn(WorkaroundComment, await File.ReadAllTextAsync(file, cancellation)));
        }

        // Assert
        named.Distinct().Order(StringComparer.Ordinal).ShouldBe(
            tests.Order(StringComparer.Ordinal),
            "The first list has the tests in WorkaroundTests.cs, the second the names in the \"Workaround\" comments in "
            + "src. AGENTS.md says how to mark a workaround.");
    }

    private static IEnumerable<string> NamesIn(Regex regex, string text)
    {
        return regex.Matches(text).Select(static match => match.Groups["test"].Value);
    }
}
