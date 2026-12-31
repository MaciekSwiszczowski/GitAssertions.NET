using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using CliWrap;

namespace GitAssertions.Testing;

/// <summary>
/// Finds the git that <see cref="GitCli"/> starts. It asks the git on PATH for its version, refuses a missing or too
/// old one with a message that says what to install, and on Windows looks for the real git behind the launcher.
/// </summary>
internal static partial class GitProgram
{
    /// <summary>The name git is looked up by on PATH. Error messages print a command with this name too.</summary>
    public const string Executable = "git";

    /// <summary>
    /// The first git that reads <c>GIT_CONFIG_GLOBAL</c>. An older one ignores it, and the tests would read the user's
    /// own config. https://github.com/git/git/blob/master/Documentation/RelNotes/2.32.0.adoc
    /// </summary>
    private static readonly Version MinimumVersion = new(2, 32);

    /// <summary>
    /// The version in the output of <c>git --version</c>, such as <c>2.56.0</c> in
    /// <c>git version 2.56.0.windows.4</c>: a vendor suffix is left out.
    /// </summary>
    [GeneratedRegex(
        @"^git version (?<version>\d+\.\d+(\.\d+)?)",
        RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex VersionInOutput { get; }

    private const string InstallUrl = "https://git-scm.com/downloads";

    // What Process.Start reports when the executable is not on PATH: ERROR_FILE_NOT_FOUND and ERROR_PATH_NOT_FOUND on
    // Windows, ENOENT on Linux. Anything else is not "git is missing".
    private const int ErrorFileNotFound = 2;

    private const int ErrorPathNotFound = 3;

    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The git every call starts, installed and new enough, found on first use and kept for the process. The search takes
    /// no cancellation token: a run that is being cancelled must not record "no git" for every call after it. Each caller
    /// still stops waiting for it when its own token fires. The probe's own timeout bounds each question it asks.
    /// </summary>
    [SuppressMessage(
        "Usage",
        "VSTHRD011:Use AsyncLazy<T>",
        Justification = "Lazy<Task<T>> deadlocks when its factory needs a thread a caller is blocking, such as a UI "
                        + "thread. The factory is an async method that returns a running task at its first await, "
                        + "it awaits with ConfigureAwait(false), and every caller awaits the task instead of blocking.")]
    private static readonly Lazy<Task<string>> Program = new(static () => FindAsync(Executable));

    /// <summary>
    /// The program to start for a git call. The first call in the process searches for it, and the others get the same
    /// answer.
    /// </summary>
    /// <param name="cancellation">Ends the wait of this caller only. The search goes on for the others.</param>
    /// <inheritdoc cref="FindAsync" path="/exception"/>
    public static Task<string> GetAsync(CancellationToken cancellation)
    {
        return Program.Value.WaitAsync(cancellation);
    }

    /// <summary>
    /// Reads the version out of the output of <c>git --version</c>, such as <c>git version 2.56.0.windows.4</c>, and
    /// checks it against <see cref="MinimumVersion"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The output holds no version, or the version is too old. The message says to install or update git.
    /// </exception>
    public static Version RequireSupported(string versionOutput)
    {
        var match = VersionInOutput.Match(versionOutput);
        if (!match.Success)
        {
            throw new InvalidOperationException(
                $"Could not read the git version from \"{versionOutput.Trim()}\". Install git {MinimumVersion} or "
                + $"later: {InstallUrl}");
        }

        var version = Version.Parse(match.Groups["version"].Value);
        // Stryker disable once Equality: git prints three numbers, so its version never equals the two of the minimum.
        if (version < MinimumVersion)
        {
            throw new InvalidOperationException(
                $"git {version} is older than {MinimumVersion}, the first version that reads GIT_CONFIG_GLOBAL; an "
                + $"older git would read your own Git config in the tests. Update git: {InstallUrl}");
        }

        return version;
    }

    /// <summary>
    /// Checks the git that <paramref name="executable"/> starts, and returns the program to start from then on. On
    /// Windows that is the real <c>git.exe</c>: the one on PATH is usually Git for Windows' launcher, which starts the
    /// real one and waits for it, so every call would pay for two processes. The real one needs nothing from the
    /// launcher: it puts git's own folders, with the <c>sh</c> that runs hooks and aliases, on PATH itself, already in
    /// <see cref="MinimumVersion"/>, as long as <c>MSYSTEM</c> is not set.
    /// https://github.com/git-for-windows/git/blob/v2.32.0.windows.1/compat/mingw.c#L3364-L3386
    /// </summary>
    /// <returns>
    /// The full path of the real <c>git.exe</c>, or <paramref name="executable"/> itself when there is none in git's
    /// exec path, and on Linux and macOS, which have no launcher.
    /// </returns>
    /// <inheritdoc cref="ProbeAsync" path="/exception"/>
    public static async Task<string> FindAsync(string executable)
    {
        var probe = ProbeAsync(executable);
        // Stryker disable once Boolean: matters only under a blocked synchronization context, and no test has one.
        await probe.ConfigureAwait(false);
        // Stryker disable once Block: only a run outside Windows gets here, and there a test covers it.
        if (!OperatingSystem.IsWindows())
        {
            return executable;
        }

        // Git prints the folder with forward slashes. The full path has backslashes, which the real git expects when it
        // works out its own folders from the path it was started with.
        var question = AskAsync(executable, "--exec-path");
        // Stryker disable once Boolean: matters only under a blocked synchronization context, and no test has one.
        var execPath = await question.ConfigureAwait(false);
        var realGit = Path.GetFullPath(Path.Combine(execPath.Trim(), "git.exe"));
        return File.Exists(realGit) ? realGit : executable;
    }

    /// <summary>Runs <c>&lt;executable&gt; --version</c> and checks what answers.</summary>
    /// <exception cref="InvalidOperationException">
    /// The executable is not on PATH, fails, or is too old. The message says to install or update git.
    /// </exception>
    /// <exception cref="TimeoutException"><c>--version</c> did not finish within the probe's timeout.</exception>
    public static async Task<Version> ProbeAsync(string executable)
    {
        var question = AskAsync(executable, "--version");
        // Stryker disable once Boolean: matters only under a blocked synchronization context, and no test has one.
        var answer = await question.ConfigureAwait(false);
        return RequireSupported(answer);
    }

    /// <summary>
    /// Runs <c>&lt;executable&gt; &lt;question&gt;</c>, a question git answers about itself in any folder, and returns
    /// the answer.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The executable is not on PATH, or fails. The message says to install git.
    /// </exception>
    /// <exception cref="TimeoutException">The answer did not come within the probe's timeout.</exception>
    private static async Task<string> AskAsync(string executable, string question)
    {
        var output = new StringBuilder();
        using var timeout = new CancellationTokenSource(ProbeTimeout);

        try
        {
            // Git sets GIT_EXEC_PATH for the hooks it runs, and answers --exec-path with it. A hook's git can be
            // another one than the git on PATH, such as the one an IDE brings, and its version was not checked.
            // Stryker disable once String: a test would have to set the variable for every test in the process.
            using var task = Cli.Wrap(executable)
                .WithArguments(question)
                .WithEnvironmentVariables(static builder => builder.Set("GIT_EXEC_PATH", null))
                .WithStandardOutputPipe(PipeTarget.ToStringBuilder(output))
                .WithValidation(CommandResultValidation.None)
                .ExecuteAsync(timeout.Token);
            // Stryker disable once Boolean: matters only under a blocked synchronization context, and no test has one.
            var exitCode = (await task.ConfigureAwait(false)).ExitCode;

            if (exitCode != 0)
            {
                throw new InvalidOperationException(
                    $"\"{executable} {question}\" exited with code {exitCode}. Install git {MinimumVersion} or "
                    + $"later: {InstallUrl}");
            }
        }
        catch (Win32Exception exception) when (IsExecutableNotFound(exception))
        {
            throw new InvalidOperationException(
                $"\"{executable}\" was not found on PATH. Install git {MinimumVersion} or later: {InstallUrl}",
                exception);
        }
        // Stryker disable once Block: a test would have to wait for the whole timeout.
        catch (OperationCanceledException exception)
        {
            // Stryker disable once all: a test would have to wait for the whole timeout.
            throw new TimeoutException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"\"{executable} {question}\" did not finish within {ProbeTimeout.TotalSeconds:0.##} s."),
                exception);
        }

        return output.ToString();
    }

    /// <summary>
    /// True when starting the process failed because no such executable is on PATH.
    /// <para>
    /// Workaround (CliWrap_WrapsExceptionOfTheSystem): CliWrap wraps the exception that
    /// <see cref="System.Diagnostics.Process.Start()"/> throws in a new <see cref="Win32Exception"/> of its own. The
    /// error code of that one is whatever the last call to the system left behind, so the code is read from the inner
    /// exception as well. Once CliWrap throws the exception of the system itself, the inner one need not be read.
    /// </para>
    /// </summary>
    private static bool IsExecutableNotFound(Win32Exception exception)
    {
        return exception.NativeErrorCode is ErrorFileNotFound or ErrorPathNotFound
               || exception.InnerException is Win32Exception { NativeErrorCode: ErrorFileNotFound or ErrorPathNotFound };
    }
}
