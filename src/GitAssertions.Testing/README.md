# GitAssertions.Testing

Runs the real `git` CLI for tests that build Git repositories, so a history a test reads was written by git itself.
GitAssertions' own integration tests use it, and so can any project whose tests build repositories.

- Namespace: `GitAssertions.Testing`
- Every call is cut off from the machine and the user: no system, global or XDG config, no system attributes, and every
  inherited `GIT_` variable removed, so a hook's `GIT_DIR` cannot send a command to another repository.
- Git never waits for a person: the editor is `true` and the terminal prompt is off, and standard input is empty.
- Every commit is signed with the name, email and date the test gives, as author and committer alike.
- No background maintenance, no fsmonitor, no commit signing, and `main` as the first branch.
- A call that outlives its timeout, 15 seconds unless the test gives another, or whose token is cancelled, kills git
  and everything it started.
- A failing command throws, naming the command, its exit code, and what git wrote to standard error.
- A missing git, or one older than 2.32, the first that reads `GIT_CONFIG_GLOBAL`, throws, saying to install or update
  it, so a test fails instead of reading the user's config.

## Usage

```csharp
using GitAssertions.Testing;

var signature = new GitSignature("Fixture", "fixture@example.com", new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero));
await GitCli.RunAsync(folder, ["init", "--quiet"], signature, cancellationToken);
await GitCli.RunAsync(folder, ["commit", "--allow-empty", "--message", "First"], signature, cancellationToken);
string id = (await GitCli.RunAsync(folder, ["rev-parse", "HEAD"], signature, cancellationToken)).Trim();
```

`RunAsync` returns what git wrote to standard output, as it wrote it. `RunLineAsync` takes the arguments as one line,
quoted as on a command line, and returns the exit code and both outputs without throwing on a failing command, for a
step that may fail on purpose, such as a merge that stops on a conflict.

The package depends on [CliWrap](https://www.nuget.org/packages/CliWrap), and on neither LibGit2Sharp nor a test
framework: pass the test's own cancellation token, such as xUnit's `TestContext.Current.CancellationToken`.

## Status

Early development, kept in a local folder feed like GitAssertions 0.3, not on nuget.org. See
[docs/specification.md](https://github.com/MaciekSwiszczowski/GitAssertions.NET/blob/main/docs/specification.md#packaging).

## License

[MIT](https://github.com/MaciekSwiszczowski/GitAssertions.NET/blob/main/LICENSE)
