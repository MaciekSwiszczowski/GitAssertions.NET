# GitAssertions.Logging

Runs every check of [GitAssertions](https://github.com/MaciekSwiszczowski/GitAssertions.NET) on a repository, and
writes the run to a log on your machine. So you can look back over two months of runs, of all your repositories, for
one that crashed, took far too long, or failed for no good reason.

- Namespace: `GitAssertions.Logging`
- One call, which returns the same `RunAllResult` and throws the same exceptions as `GitAssert.Open(repoPath).RunAll()`
- One log for every repository and every test process
- A log that cannot be written never fails a test

## Usage

```csharp
using GitAssertions;
using GitAssertions.Logging;

RunAllResult all = LoggedGitAssert.RunAll(repoPath);   // the folder that contains .git
Assert.True(all.IsHealthy, all.Message);
```

`LoggedGitAssert.RunAll(repoPath, options)` takes the `RunAllOptions` of GitAssertions.

## The log

A file for each day, `runs-<date>.log`, deleted after 62 days, in this folder:

| System | Folder |
|---|---|
| Windows | `%LOCALAPPDATA%\GitAssertions` |
| Linux, WSL | `~/.local/share/GitAssertions` |
| macOS | `~/Library/Application Support/GitAssertions` |

Every run writes two entries with the same `RunId`: `started`, and then `finished`, or `failed` with the exception when
it threw. A `started` alone means that the process ended during the run, such as by a crash in native code, which no
`catch` sees, or that someone stopped the tests.

```json
{
  "Time": "2026-01-15T11:15:02.4170312+01:00",
  "Event": "finished",
  "RunId": "7f3a90c1",
  "Repo": "C:\\src\\shop",
  "Branch": "main",
  "Healthy": false,
  "DurationMs": 68.3,
  "AllocatedKB": 543,
  "TrackedFiles": 315,
  "Version": "0.4.0+1a2b3c4d5e6f708192a3b4c5d6e7f8091a2b3c4d",
  "Files": {
    "NoUntrackedFiles": [
      "src/a.cs"
    ]
  },
  "Report": [
    "1 of 6 Git checks failed.",
    "",
    "NoUntrackedFiles: 1 untracked file found.",
    "  src/a.cs",
    "Fix:",
    "  git add -- :/src/a.cs"
  ]
}
```

- `DurationMs` is the time of opening the repository and running the checks.
- `AllocatedKB` is the managed memory that the run allocated, freed or not. Tests that run beside it do not change it,
  and the native memory of libgit2 is not in it.
- The file holds one JSON object after another, which is no single JSON document. In .NET, read it with a
  `Utf8JsonReader` and `AllowMultipleValues`.
- The log holds paths and file names, and never the content of a file.

## Status

Early development, kept in a local folder feed like GitAssertions, not on nuget.org, and released with it under the same
version. See
[docs/specification.md](https://github.com/MaciekSwiszczowski/GitAssertions.NET/blob/main/docs/specification.md#run-log).
