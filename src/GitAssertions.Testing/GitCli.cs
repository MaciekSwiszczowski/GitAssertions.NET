using System.Globalization;
using System.Text;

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
public static class GitCli
{
    /// <summary>
    /// Long enough for a loaded build agent and for antivirus scanning a freshly written <c>.git</c> folder; a git call
    /// in a throwaway repository takes well under a second.
    /// </summary>
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(15);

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
        var command = $"{GitProgram.Executable} {string.Join(' ', arguments)}";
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
            workingDirectory,
            $"{GitProgram.Executable} {arguments}",
            argumentText,
            signature,
            DefaultTimeout,
            cancellation);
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
    /// off the first two, and the isolation in <see cref="GitEnvironment"/> removes the third.</item>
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
        var search = GitProgram.GetAsync(cancellation);
        // Stryker disable once Boolean: matters only under a blocked synchronization context, and no test has one.
        var program = await search.ConfigureAwait(false);

        var standardOutput = new StringBuilder();
        var standardError = new StringBuilder();
        var environment = GitEnvironment.For(signature);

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
}
