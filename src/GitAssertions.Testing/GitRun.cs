namespace GitAssertions.Testing;

/// <summary>
/// How one git call ended, as <see cref="GitCli.RunLineAsync"/> returns it: its exit code and what it wrote to standard
/// output and standard error.
/// </summary>
/// <param name="ExitCode">git's exit code: 0 for success.</param>
/// <param name="StandardOutput">What git wrote to standard output, as it wrote it.</param>
/// <param name="StandardError">What git wrote to standard error, as it wrote it.</param>
public sealed record GitRun(int ExitCode, string StandardOutput, string StandardError);
