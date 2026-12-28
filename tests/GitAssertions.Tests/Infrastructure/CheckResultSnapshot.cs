using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

using Xunit.v3;

namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// The snapshot every check test ends in. A <see cref="CheckResult"/>, or the <see cref="RunAllResult"/> of RunAll, is
/// rendered as text and compared with a reviewed <c>.verified.txt</c> file beside the test class. One file pins the
/// whole result, so a change to a message is one reviewed diff, not a hunt through string literals.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>A failing scenario ends in <see cref="Verify(CheckResult, string)"/> and has a file of its own.</item>
/// <item>A healthy one ends in <see cref="VerifyHealthy(string, CheckResult, string)"/>. All healthy scenarios of a
/// check share one file.</item>
/// <item>The test asserts nothing else, because the file holds the whole result.</item>
/// <item>Write a new verified file by hand, before the first run. A file accepted from a first run pins whatever the
/// code printed, mistakes included.</item>
/// </list>
/// </remarks>
internal static class CheckResultSnapshot
{
    /// <summary>
    /// The line that ends git's block in a script's snapshot, above the RunAll result. No command and no RunAll line
    /// starts with it.
    /// </summary>
    private const string GitBlockEnd = "---";

    /// <summary>
    /// The backslash is named because Linux allows it in a file name, and Verify refuses it there too.
    /// </summary>
    private static readonly char[] NotInFileNames = [.. Path.GetInvalidFileNameChars(), '\\'];

    /// <summary>
    /// Verifies <paramref name="result"/> against the snapshot of the calling test,
    /// <c>&lt;TestClass&gt;.&lt;TestMethod&gt;.verified.txt</c>. <paramref name="sourceFile"/> is the caller's file,
    /// which tells Verify where the test class lives; leave it to the compiler.
    /// </summary>
    public static Task Verify(CheckResult result, [CallerFilePath] string sourceFile = "")
    {
        return Compare(Render(result), new VerifySettings(), sourceFile);
    }

    /// <summary>
    /// Verifies <paramref name="result"/>, what <see cref="GitAssert.RunAll()"/> returned, against the snapshot of the
    /// calling test, <c>&lt;TestClass&gt;.&lt;TestMethod&gt;.verified.txt</c>.
    /// </summary>
    public static Task Verify(RunAllResult result, [CallerFilePath] string sourceFile = "")
    {
        return Compare(Render(result), new VerifySettings(), sourceFile);
    }

    /// <summary>
    /// Verifies <paramref name="result"/> against the one snapshot that every healthy scenario of
    /// <paramref name="rule"/> shares, <c>&lt;rule&gt;.IsHealthy.verified.txt</c>, because a healthy result is the
    /// same whatever the scenario. The test names the rule it expects, so a result from another check, or a failing
    /// result, can never match some other file.
    /// </summary>
    public static Task VerifyHealthy(string rule, CheckResult result, [CallerFilePath] string sourceFile = "")
    {
        return Compare(Render(result), SharedHealthySettings(rule), sourceFile);
    }

    /// <summary>
    /// Verifies <paramref name="result"/>, what <see cref="GitAssert.RunAll()"/> returned, against the one snapshot
    /// every healthy RunAll shares, <c>&lt;rule&gt;.IsHealthy.verified.txt</c>, with <paramref name="rule"/> the name
    /// of <see cref="GitAssert.RunAll()"/>. As for a single check, the test names the file it expects, never the
    /// result. A RunAll that skipped checks names them in its message, so it ends in
    /// <see cref="Verify(RunAllResult, string)"/> instead.
    /// </summary>
    public static Task VerifyHealthy(string rule, RunAllResult result, [CallerFilePath] string sourceFile = "")
    {
        return Compare(Render(result), SharedHealthySettings(rule), sourceFile);
    }

    /// <summary>
    /// Verifies what git answered about the repository a script built, and what <see cref="GitAssert.RunAll()"/>
    /// returned for it, against <c>&lt;fileName&gt;.verified.txt</c>.
    /// </summary>
    /// <remarks>
    /// A healthy result is pinned for each script too. Never pick the shared healthy file from the actual result: a
    /// script that should fail but comes out healthy would then pass. Never scrub git's answers either: a git version
    /// that answers differently must fail the test.
    /// </remarks>
    /// <param name="fileName">
    /// The script's file name without its <c>.script.txt</c>, so the script and its snapshot sit side by side under the
    /// test class.
    /// </param>
    /// <param name="gitAnswers">Git's answers. They come first in the file, above a line of <c>---</c>.</param>
    /// <param name="result">What <see cref="GitAssert.RunAll()"/> returned. It comes last in the file.</param>
    /// <param name="sourceFile">The caller's file; leave it to the compiler.</param>
    public static Task VerifyScript(
        string fileName,
        IReadOnlyList<GitAnswer> gitAnswers,
        RunAllResult result,
        [CallerFilePath] string sourceFile = "")
    {
        var settings = new VerifySettings();
        settings.UseFileName(fileName);
        return Compare(Render(gitAnswers) + Render(result), settings, sourceFile);
    }

    private static VerifySettings SharedHealthySettings(string rule)
    {
        var settings = new VerifySettings();
        settings.UseTypeName(rule);
        settings.UseMethodName("IsHealthy");

        // The verified file is shared, but each test still writes its own received file, named after the test. With
        // one shared name, tests in classes that run in parallel fail with an IOException writing the same file, and
        // a passing test deletes the received file a failing one has just written.
        settings.UseTextForParameters(ReceivedFileName());
        settings.IgnoreParametersForVerified();
        return settings;
    }

    private static Task Compare(string text, VerifySettings settings, string sourceFile)
    {
        // Nothing here belongs to the machine: every path is relative to the repository. On Linux Verify would take
        // the /tmp/ in ":/tmp/notes.txt" for the machine's temp folder and print ":{TempPath}notes.txt".
        // https://github.com/VerifyTests/Verify/blob/32.0.0/docs/scrubbers.md#directory-scrubbers
        settings.DisableScrubbers();

        // Verify takes no cancellation token, so the test's deadline bounds the wait here: when the Timeout fires,
        // the await ends with the run instead of leaving the comparison running on a background thread.
        // ReSharper disable once ExplicitCallerInfoArgument - this is a needed workaround
        return Verifier.Verify(text, settings, sourceFile).ToTask()
            .WaitAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// The running test as <c>Class.Method</c>, then each theory argument after an underscore, with every character a
    /// file name cannot hold replaced by <c>-</c>, as Verify does for its own parameter names.
    /// </summary>
    private static string ReceivedFileName()
    {
        var test = (IXunitTest)TestContext.Current.Test!;
        var name = $"{test.TestCase.TestClassSimpleName}.{test.TestCase.TestMethodName}{string.Concat(
            test.TestMethodArguments.Select(static argument =>
                $"_{Convert.ToString(argument, CultureInfo.InvariantCulture)}"))}";
        return string.Concat(name.Select(static character => NotInFileNames.Contains(character) ? '-' : character));
    }

    /// <summary>
    /// Each answer is its command on a line ending in a colon, then each line git printed, exactly as printed and
    /// indented by two spaces. A command that printed nothing is its line alone. After the last answer comes a line of
    /// <see cref="GitBlockEnd"/>. Without it, a last command that printed nothing would read as the first line of the
    /// RunAll result below it: <c>git ls-files -i -c --exclude-standard: IsHealthy: False</c>.
    /// </summary>
    private static string Render(IReadOnlyList<GitAnswer> gitAnswers)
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
    private static string Render(CheckResult result)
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
    private static string Render(RunAllResult result)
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
