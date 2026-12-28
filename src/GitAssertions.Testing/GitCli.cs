using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using CliWrap;
using CliWrap.Builders;

namespace GitAssertions.Testing;

/// <summary>
/// Runs the real git CLI for tests that build Git repositories. A test can then read a history that git itself wrote,
/// or a state that a library such as libgit2 cannot set up, for example an open bisect. Every commit git makes carries
/// the name, the email and the date of the <see cref="GitSignature"/> the caller gives.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Git is cut off from the machine's and the user's config, and from the <c>GIT_</c> variables this process
/// inherited, so a test gives the same result on every machine.</item>
/// <item>Git never waits for a person: it opens no editor and asks for no password, and its standard input is empty and
/// closed.</item>
/// <item>A call that times out or is cancelled kills git's whole process tree, and waits until it has exited before it
/// throws.</item>
/// <item>A missing git, or one older than 2.32, throws, saying to install or update it. So a test fails instead of
/// skipping: a skipped layer goes unnoticed.</item>
/// </list>
/// </remarks>
public static partial class GitCli
{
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

    private const string Executable = "git";

    private const string InstallUrl = "https://git-scm.com/downloads";

    // What Process.Start reports when the executable is not on PATH: ERROR_FILE_NOT_FOUND and ERROR_PATH_NOT_FOUND on
    // Windows, ENOENT on Linux. Anything else is not "git is missing".
    private const int ErrorFileNotFound = 2;

    private const int ErrorPathNotFound = 3;

    /// <summary>
    /// Long enough for a loaded build agent and for antivirus scanning a freshly written <c>.git</c> folder; a git call
    /// in a throwaway repository takes well under a second.
    /// </summary>
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(15);

    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Set on every git call, in front of its own arguments, as <c>-c name=value</c>. No background maintenance
    /// (<c>gc.auto</c>, <c>maintenance.auto</c>), and no fsmonitor, because that process outlives git and keeps the temp
    /// folder locked. <c>init.defaultBranch</c> and <c>commit.gpgsign</c> make <c>git init</c> and <c>git commit</c> behave
    /// the same on every machine and git version.
    /// </summary>
    private static readonly string[] ConfigArguments =
    [
        "-c", "gc.auto=0",
        "-c", "maintenance.auto=false",
        "-c", "core.fsmonitor=false",
        "-c", "init.defaultBranch=main",
        "-c", "commit.gpgsign=false",
    ];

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
    private static readonly Lazy<Task<string>> Program = new(static () => FindProgramAsync(Executable));

    /// <summary>
    /// An empty folder for <c>XDG_CONFIG_HOME</c>, made on first use and deleted when the process exits. Empty and never
    /// written to, so every git call, in parallel tests too, can share it.
    /// </summary>
    private static readonly Lazy<string> EmptyConfigHome = new(CreateEmptyConfigHome);

    /// <summary>
    /// Runs git in <paramref name="workingDirectory"/> and returns what it wrote to standard output. Throws when git
    /// exits with a failure, or does not finish within 15 seconds.
    /// </summary>
    /// <param name="workingDirectory">The folder git runs in, such as the working folder of a repository.</param>
    /// <param name="arguments">The arguments, each one passed to git as one argument, spaces and quotes included.</param>
    /// <param name="signature">The author and committer of a commit the command makes, and its date.</param>
    /// <param name="cancellation">Ends the call: git and everything it started are killed first.</param>
    /// <inheritdoc cref="RunAsync(string, IReadOnlyList{string}, GitSignature, TimeSpan, CancellationToken)" path="/exception"/>
    public static Task<string> RunAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        GitSignature signature,
        CancellationToken cancellation)
    {
        return RunAsync(workingDirectory, arguments, signature, DefaultTimeout, cancellation);
    }

    /// <summary>
    /// Runs git in <paramref name="workingDirectory"/> and returns what it wrote to standard output.
    /// </summary>
    /// <param name="workingDirectory">The folder git runs in, such as the working folder of a repository.</param>
    /// <param name="arguments">The arguments, each one passed to git as one argument, spaces and quotes included.</param>
    /// <param name="signature">The author and committer of a commit the command makes, and its date.</param>
    /// <param name="timeout">How long git may take before it and everything it started are killed.</param>
    /// <param name="cancellation">Ends the call: git and everything it started are killed first.</param>
    /// <exception cref="InvalidOperationException">
    /// git is missing or too old, or exited with a failure. The message names the command and what git said.
    /// </exception>
    /// <exception cref="TimeoutException">
    /// git did not finish within <paramref name="timeout"/>. It and everything it started were killed first.
    /// </exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellation"/> ended the call.</exception>
    public static async Task<string> RunAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        GitSignature signature,
        TimeSpan timeout,
        CancellationToken cancellation)
    {
        var command = $"{Executable} {string.Join(' ', arguments)}";
        var argumentText = new ArgumentsBuilder().Add(ConfigArguments).Add(arguments).Build();

        var execution = ExecuteAsync(workingDirectory, command, argumentText, signature, timeout, cancellation);
        // Stryker disable once Boolean: matters only under a blocked synchronization context, and no test has one.
        var run = await execution.ConfigureAwait(false);
        return run.ExitCode != 0
            ? throw new InvalidOperationException(
                $"{command} exited with code {run.ExitCode}.{Environment.NewLine}{run.StandardError.Trim()}")
            : run.StandardOutput;
    }

    /// <summary>
    /// Runs git with <paramref name="arguments"/> exactly as written, such as <c>commit -m "Add readme"</c>, and
    /// returns how it ended. A failure does not throw: a script line may fail on purpose, as a conflicting merge
    /// does, and the state git leaves is what the test checks.
    /// </summary>
    /// <param name="workingDirectory">The folder git runs in, such as the working folder of a repository.</param>
    /// <param name="arguments">The arguments as one line, quoted as on a command line.</param>
    /// <param name="signature">The author and committer of a commit the command makes, and its date.</param>
    /// <param name="cancellation">Ends the call: git and everything it started are killed first.</param>
    /// <exception cref="InvalidOperationException">git is missing or too old.</exception>
    /// <exception cref="TimeoutException">
    /// git did not finish within 15 seconds. It and everything it started were killed first.
    /// </exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellation"/> ended the call.</exception>
    public static Task<GitRun> RunLineAsync(
        string workingDirectory,
        string arguments,
        GitSignature signature,
        CancellationToken cancellation)
    {
        var argumentText = new ArgumentsBuilder().Add(ConfigArguments).Build() + " " + arguments;
        return ExecuteAsync(
            workingDirectory, $"{Executable} {arguments}", argumentText, signature, DefaultTimeout, cancellation);
    }

    /// <summary>
    /// Runs git once and returns how it ended. Process handling is CliWrap's alone, with no Windows job object, so the
    /// runner works on Linux too.
    /// <list type="bullet">
    /// <item>The forceful token is the caller's token linked with the timeout. Cancelling it kills git's whole process
    /// tree and waits until it has exited. The graceful token is never used: on Windows it starts a helper program to
    /// send Ctrl+C.</item>
    /// <item>A tree kill misses a child whose parent has already exited. The children git is known to leave running are
    /// background maintenance, the fsmonitor daemon, and a credential-cache helper. <see cref="ConfigArguments"/> turn
    /// off the first two, and the isolation in <see cref="CreateEnvironment"/> removes the third.</item>
    /// <item>Standard output and standard error are read at the same time. Line-ending warnings fill the standard error
    /// pipe, so a reader that finished one stream before the other would deadlock.</item>
    /// <item>Standard input stays CliWrap's default, empty and closed, so git never waits for input.</item>
    /// </list>
    /// </summary>
    private static async Task<GitRun> ExecuteAsync(
        string workingDirectory,
        string command,
        string argumentText,
        GitSignature signature,
        TimeSpan timeout,
        CancellationToken cancellation)
    {
        var search = Program.Value.WaitAsync(cancellation);
        // Stryker disable once Boolean: matters only under a blocked synchronization context, and no test has one.
        var program = await search.ConfigureAwait(false);

        var standardOutput = new StringBuilder();
        var standardError = new StringBuilder();
        var environment = CreateEnvironment(InheritedNames(), EmptyConfigHome.Value, signature);

        using var timeoutSource = new CancellationTokenSource(timeout);
        using var forceful = CancellationTokenSource.CreateLinkedTokenSource(cancellation, timeoutSource.Token);

        using var task = Cli.Wrap(program)
            .WithWorkingDirectory(workingDirectory)
            .WithArguments(argumentText)
            .WithEnvironmentVariables(builder => builder.Set(environment))
            .WithStandardOutputPipe(PipeTarget.ToStringBuilder(standardOutput))
            .WithStandardErrorPipe(PipeTarget.ToStringBuilder(standardError))
            .WithValidation(CommandResultValidation.None)
            .ExecuteAsync(forceful.Token);
        var processId = task.ProcessId;

        try
        {
            // Stryker disable once Boolean: matters only under a blocked synchronization context, and no test has one.
            var exitCode = (await task.ConfigureAwait(false)).ExitCode;
            return new GitRun(exitCode, standardOutput.ToString(), standardError.ToString());
        }
        catch (OperationCanceledException exception) when (
            // Stryker disable once Logical: only a cancellation in the same instant as the timeout shows a difference.
            !cancellation.IsCancellationRequested && timeoutSource.IsCancellationRequested)
        {
            throw new TimeoutException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{command} (PID {processId}) did not finish within {timeout.TotalSeconds:0.##} s and was killed."),
                exception);
        }
    }

    /// <summary>
    /// The environment variables to set on every git call; a null value removes one.
    /// <list type="bullet">
    /// <item>Every inherited <c>GIT_</c> variable is removed. Inside a git hook, git can set <c>GIT_DIR</c> and
    /// <c>GIT_INDEX_FILE</c>, and they would send the command to the repository the hook runs in instead of the one the
    /// caller names.</item>
    /// <item><c>MSYSTEM</c> is removed too: the real git puts its own folders on PATH only when it is not set
    /// (<see cref="FindProgramAsync"/>).</item>
    /// <item>Then come the isolation and the caller's signature. A variable that was inherited too gets the runner's
    /// value.</item>
    /// </list>
    /// </summary>
    /// <param name="inheritedNames">The names of the variables this process has.</param>
    /// <param name="emptyConfigHome">
    /// An empty folder for <c>XDG_CONFIG_HOME</c>. <c>GIT_CONFIG_GLOBAL</c> does not cover the user's global ignore and
    /// attributes files, <c>git/ignore</c> and <c>git/attributes</c> under <c>$XDG_CONFIG_HOME</c> or under
    /// <c>~/.config</c>, and a global ignore rule changes what <c>git status</c> reports.
    /// </param>
    /// <param name="signature">The author and committer of every commit the call makes, and its date.</param>
    internal static IReadOnlyDictionary<string, string?> CreateEnvironment(
        IEnumerable<string> inheritedNames,
        string emptyConfigHome,
        GitSignature signature)
    {
        // Variable names are case-insensitive on Windows, and removing a lower-case git_ variable elsewhere is harmless.
        var environment = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in inheritedNames.Where(
                     static name => name.StartsWith("GIT_", StringComparison.OrdinalIgnoreCase)
                                    || name.Equals("MSYSTEM", StringComparison.OrdinalIgnoreCase)))
        {
            environment[name] = null;
        }

        // Git reads no config but the repository's own: no system config or attributes, and a global config that is the
        // null device, which is always empty.
        environment["GIT_CONFIG_NOSYSTEM"] = "1";
        environment["GIT_CONFIG_GLOBAL"] =
            // Stryker disable once Conditional,String: git on Windows takes both names, and only Windows runs Stryker.
            OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        environment["GIT_ATTR_NOSYSTEM"] = "1";
        environment["XDG_CONFIG_HOME"] = emptyConfigHome;

        // Git never waits for a person: no credential prompt, and no editor, which on Windows can open a window on
        // the user's desktop. The runner's values win and no call can add its own, so no test can edit the todo list
        // of an interactive rebase. That limit is accepted.
        environment["GIT_TERMINAL_PROMPT"] = "0";
        environment["GIT_EDITOR"] = "true";
        environment["GIT_SEQUENCE_EDITOR"] = "true";

        // git status otherwise rewrites the index.
        environment["GIT_OPTIONAL_LOCKS"] = "0";

        // A commit is signed as the caller says, never from the machine's config or clock, so it is the same on every
        // machine. Both dates, because git log sorts by the committer date.
        var date = signature.When.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);
        environment["GIT_AUTHOR_NAME"] = signature.Name;
        environment["GIT_AUTHOR_EMAIL"] = signature.Email;
        environment["GIT_AUTHOR_DATE"] = date;
        environment["GIT_COMMITTER_NAME"] = signature.Name;
        environment["GIT_COMMITTER_EMAIL"] = signature.Email;
        environment["GIT_COMMITTER_DATE"] = date;

        return environment;
    }

    /// <summary>
    /// Reads the version out of the output of <c>git --version</c>, such as <c>git version 2.56.0.windows.4</c>, and
    /// checks it against <see cref="MinimumVersion"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The output holds no version, or the version is too old. The message says to install or update git.
    /// </exception>
    internal static Version RequireSupported(string versionOutput)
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
    internal static async Task<string> FindProgramAsync(string executable)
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
    internal static async Task<Version> ProbeAsync(string executable)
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
    /// True when starting the process failed because no such executable is on PATH. CliWrap wraps the exception
    /// <see cref="System.Diagnostics.Process.Start()"/> throws in a new <see cref="Win32Exception"/> of its own, which
    /// has lost the native error code, so the code is read from the inner exception as well.
    /// </summary>
    private static bool IsExecutableNotFound(Win32Exception exception)
    {
        return exception.NativeErrorCode is ErrorFileNotFound or ErrorPathNotFound
               || exception.InnerException is Win32Exception { NativeErrorCode: ErrorFileNotFound or ErrorPathNotFound };
    }

    private static IEnumerable<string> InheritedNames()
    {
        return Environment.GetEnvironmentVariables().Keys.Cast<string>();
    }

    private static string CreateEmptyConfigHome()
    {
        var path = Directory.CreateTempSubdirectory("git-config-home-").FullName;
        // Stryker disable once all: it runs when the process exits, after the last test.
        AppDomain.CurrentDomain.ProcessExit += (_, _) => DeleteEmptyFolder(path);
        return path;
    }

    // Runs as the process exits, where an exception would end it with a crash instead of the test result. A folder that
    // cannot be deleted then is empty, so it is left in the temp folder.
    // Stryker disable once all: it runs when the process exits, after the last test.
    private static void DeleteEmptyFolder(string path)
    {
        try
        {
            Directory.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Left behind, empty: see above.
        }
    }
}
