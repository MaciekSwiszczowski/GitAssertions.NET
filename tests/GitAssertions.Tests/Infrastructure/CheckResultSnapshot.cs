using System.Globalization;
using System.Runtime.CompilerServices;

using Xunit.v3;

namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// The snapshot every check test ends in. A <see cref="CheckResult"/>, or the <see cref="RunAllResult"/> of RunAll, is
/// rendered as text (<see cref="SnapshotText"/>). Verify, the snapshot library of these tests, compares it with a
/// reviewed <c>.verified.txt</c> file beside the test class, the verified file. One file pins the whole result, so a
/// change to a message is one reviewed diff, not a hunt through string literals.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>A failing scenario ends in <see cref="Verify(CheckResult, string)"/> and has a file of its own. The rows of a
/// theory that all fail in the same way share one (<see cref="VerifySameForEveryRow"/>).</item>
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
        return Compare(SnapshotText.Render(result), new VerifySettings(), sourceFile);
    }

    /// <summary>
    /// Verifies <paramref name="result"/> against the one snapshot that all rows of the calling theory share,
    /// <c>&lt;TestClass&gt;.&lt;TestMethod&gt;.verified.txt</c>, for a theory whose rows must all fail in the same way.
    /// </summary>
    public static Task VerifySameForEveryRow(CheckResult result, [CallerFilePath] string sourceFile = "")
    {
        var settings = new VerifySettings();
        ShareVerifiedFile(settings);
        return Compare(SnapshotText.Render(result), settings, sourceFile);
    }

    /// <summary>
    /// Verifies <paramref name="result"/>, what <see cref="GitAssert.RunAll()"/> returned, against the snapshot of the
    /// calling test, <c>&lt;TestClass&gt;.&lt;TestMethod&gt;.verified.txt</c>.
    /// </summary>
    public static Task Verify(RunAllResult result, [CallerFilePath] string sourceFile = "")
    {
        return Compare(SnapshotText.Render(result), new VerifySettings(), sourceFile);
    }

    /// <summary>
    /// Verifies <paramref name="result"/> against the one snapshot that every healthy scenario of
    /// <paramref name="rule"/> shares, <c>&lt;rule&gt;.IsHealthy.verified.txt</c>, because a healthy result is the
    /// same whatever the scenario. The test names the rule it expects, so a result from another check, or a failing
    /// result, can never match some other file.
    /// </summary>
    public static Task VerifyHealthy(string rule, CheckResult result, [CallerFilePath] string sourceFile = "")
    {
        return Compare(SnapshotText.Render(result), SharedHealthySettings(rule), sourceFile);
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
        return Compare(SnapshotText.Render(result), SharedHealthySettings(rule), sourceFile);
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
        return Compare(SnapshotText.Render(gitAnswers) + SnapshotText.Render(result), settings, sourceFile);
    }

    private static VerifySettings SharedHealthySettings(string rule)
    {
        var settings = new VerifySettings();
        settings.UseTypeName(rule);
        settings.UseMethodName("IsHealthy");
        ShareVerifiedFile(settings);
        return settings;
    }

    private static void ShareVerifiedFile(VerifySettings settings)
    {
        // The verified file is shared, but each test still writes its own received file, named after the test. With
        // one shared name, tests in classes that run in parallel fail with an IOException writing the same file, and
        // a passing test deletes the received file a failing one has just written.
        settings.UseTextForParameters(ReceivedFileName());
        settings.IgnoreParametersForVerified();
    }

    private static Task Compare(string text, VerifySettings settings, string sourceFile)
    {
        // Nothing here belongs to the machine: every path is relative to the repository. On Linux Verify would take
        // the /tmp/ in ":/tmp/notes.txt" for the machine's temp folder and print ":{TempPath}notes.txt".
        // https://github.com/VerifyTests/Verify/blob/32.0.0/docs/scrubbers.md#directory-scrubbers
        settings.DisableScrubbers();

        // Verify takes no cancellation token, so the test's deadline bounds the wait here: when the Timeout fires,
        // the await ends with the run instead of leaving the comparison running on a background thread.
        // ReSharper disable once ExplicitCallerInfoArgument - the file of the test, not of this helper
        return Verifier.Verify(text, settings, sourceFile).ToTask()
            .WaitAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// The running test as <c>Class.Method</c>, then each theory argument after an underscore, with every character a
    /// file name cannot hold replaced by <c>-</c> and its number: <c>-9</c> for a tab. The number keeps two rows of a
    /// theory apart that differ only in such a character, because Verify refuses to use one name twice.
    /// </summary>
    private static string ReceivedFileName()
    {
        var test = (IXunitTest)TestContext.Current.Test!;
        var name = $"{test.TestCase.TestClassSimpleName}.{test.TestCase.TestMethodName}{string.Concat(
            test.TestMethodArguments.Select(static argument =>
                $"_{Convert.ToString(argument, CultureInfo.InvariantCulture)}"))}";
        return string.Concat(name.Select(static character =>
            NotInFileNames.Contains(character)
                ? string.Create(CultureInfo.InvariantCulture, $"-{(int)character}")
                : $"{character}"));
    }
}
