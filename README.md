# GitAssertions.NET

A small .NET library of xUnit-friendly checks that fail when an AI agent (or anyone) leaves a Git repository in a broken state: untracked files, unstaged changes, merge conflicts, an unfinished merge or rebase, tracked files that should be ignored, or names that differ only in letter case.

- Namespace: `GitAssertions`
- Read-only: it only inspects the repository and never changes it.
- Every failure message lists the offending paths and gives a ready-to-paste `Fix:` command, which works in every folder of the repository, or says that it is for the root. Deleting untracked files and discarding edits cannot be undone, and aborting a merge throws away the conflicts resolved so far, so the message says so in words and gives no command for them. One fix of `NoNameClashes` cannot do without `git restore`, and the line above it says that it throws away unstaged edits.
- Git access is powered internally by LibGit2Sharp; the public API exposes only the library's own types.

See [docs/specification.md](https://github.com/MaciekSwiszczowski/GitAssertions.NET/blob/main/docs/specification.md) for the design and [docs/tasks.md](https://github.com/MaciekSwiszczowski/GitAssertions.NET/blob/main/docs/tasks.md) for the task list.

## Install

The package is `GitAssertions`. It targets .NET 11, so a project that installs it targets .NET 11 or later. It is not on nuget.org yet (see Status), so install it from the folder that holds the `.nupkg`:

```
dotnet add package GitAssertions --source <folder>
```

A project whose GitHub build must restore it too commits the `.nupkg` in a folder of its own and names that folder in a `nuget.config`: see [Packaging](https://github.com/MaciekSwiszczowski/GitAssertions.NET/blob/main/docs/specification.md#packaging) in the spec.

The package depends on [LibGit2Sharp](https://www.nuget.org/packages/LibGit2Sharp) 0.32.0 or later, which brings the native libgit2 library for Windows, Linux, and macOS. If your own code uses LibGit2Sharp too, your project gets one LibGit2Sharp version, shared with this package, and with it one native libgit2 library, whose file name is fixed for each LibGit2Sharp version.

## Usage

A test in your own repository that fails when an agent leaves it in a broken state, here with xUnit:

```csharp
using GitAssertions;
using Xunit;

public class RepositoryTests
{
    [Fact]
    public void Repository_IsHealthy()
    {
        string repoPath = "path/to/your/repository";   // the folder that contains .git
        GitAssert git = GitAssert.Open(repoPath);

        CheckResult result = git.NoUntrackedFiles();
        Assert.True(result.IsHealthy, result.Message);

        RunAllResult all = git.RunAll();            // every check below, in one call
        Assert.True(all.IsHealthy, all.Message);
    }
}
```

`GitAssert` keeps only the path, so there is nothing to dispose, and one instance can be shared between tests. Each call opens the repository, reads it, and closes it before it returns.

## Checks

| Check | Fails when | Passes for |
|---|---|---|
| `NoUntrackedFiles` | a file in the working tree is neither tracked nor ignored. Every such file is listed by its full path, also inside a new folder. | ignored files, empty folders, edits and deletes of tracked files, staged files |
| `NoUnstagedChanges` | a tracked file differs from the index: it was edited or deleted and the change is not staged. A file moved without `git mv` is listed as its old path, deleted; its new path is untracked. | untracked files, staged changes, line endings and the executable bit where Git ignores them (see below) |
| `NoConflicts` | a file still has an unresolved conflict from a merge, pull, rebase, cherry-pick, revert, or stash pop: Git keeps its conflicting versions, and refuses to commit, until the file is resolved and staged with `git add`. Binary files and files one side deleted are included, although they hold no conflict markers. | conflicts resolved and staged, even when conflict markers were left in the file (see below) |
| `NoOperationInProgress` | a merge, rebase, cherry-pick, or revert (of one commit or several) is stopped halfway, usually on a conflict but also without one (a merge stopped before its commit, a rebase stopped at an `edit` step), and was neither finished with `--continue` nor given up with `--abort`. The message names the operation and the command that finishes it, which opens no editor, says in words what aborting throws away, and lists no file. A bisect left open fails too, and `git bisect reset` ends it. Any other operation libgit2 reports, such as `git am`, gets a generic message that names it as libgit2 does and points to `git status`. | a repository with no operation in progress |
| `NoTrackedIgnoredFiles` | a tracked file matches an ignore rule from a `.gitignore` file, `.git/info/exclude`, or `core.excludesFile`: a rule hides only untracked files, so a file committed before its rule, or forced in with `git add -f`, stays tracked. A folder that is itself ignored, with every tracked file in it ignored, such as `bin/`, is one entry with its file count; any other file is listed on its own. | untracked ignored files, tracked files no rule matches, files a `!` rule brings back |
| `NoNameClashes` | two names in one folder that Git tracks differ only in letter case: two files (`Notes.txt` and `notes.txt`), a file and a folder (`Docs` and `docs/`), or one folder in two spellings (`Src/` and `src/`). Linux keeps them apart; Windows, and macOS by default, take them for one, so a file is missing there. The check reads only what Git tracks, so it fails on Linux too. | the same name in two different folders |

`RunAll()` runs the six checks above one after another and returns a `RunAllResult`:

- `Results`: one `CheckResult` per check, healthy ones included, in the order of the table.
- `Failures`: the results that failed. `IsHealthy` is true only when there are none.
- `Message`: `All Git checks passed.`, or a header such as `2 of 6 Git checks failed.` followed by each failing check's own message, unchanged, so one run names every broken rule.
- `TrackedFileCount`: how many files Git tracks. A file with an unresolved conflict counts once, and untracked files do not count.
- `Duration`: how long the whole call took.

The last two are for a log. A healthy message says only that the checks passed, so log every run to see that they looked at the repository, and what they cost. The library writes no log itself:

```csharp
output.WriteLine($"{all.TrackedFileCount} files, {all.Duration.TotalMilliseconds:F0} ms. {all.Message}");
```

`output` is xUnit's `ITestOutputHelper` here.

A second package, `GitAssertions.Logging`, does write one. `LoggedGitAssert.RunAll(repoPath)` returns the same result, and adds the run to a daily log in your local app data, with the branch, the memory, and any exception. Every repository on the machine shares the log, and a file is kept for 62 days. See [its README](https://github.com/MaciekSwiszczowski/GitAssertions.NET/blob/main/src/GitAssertions.Logging/README.md).

A failing check does not stop `RunAll`. A check that throws does: `RunAll` throws that check's exception, and the checks after it do not run, because a repository one check cannot read usually fails the others too. Each check gives the answer it gives when you call it by itself, but `RunAll` is faster than the six calls: it opens the repository once, and does the work the checks have in common once.

To leave checks out of `RunAll`, list them in its options. `GitCheck` has a member for every check in the table:

```csharp
RunAllResult all = git.RunAll(new RunAllOptions { Skip = [GitCheck.NoUnstagedChanges] });
```

A skipped check does not run, is not in `Results`, and does not count in the header. `Message` names it on a line of its own, `Skipped: NoUnstagedChanges.`, also when every other check passed, so a skip is never silent. No failure message suggests this option, because an agent told to make the tests pass would skip the check instead of fixing the repository. A check you call by itself always runs. A team that works only on Linux may want to skip `NoNameClashes`.

To keep a `.gitignore` rule from getting lost, for example in an agent's edit, list the paths that Git must go on ignoring:

```csharp
RunAllResult all = git.RunAll(new RunAllOptions { MustBeIgnored = ["secrets/", ".env"] });
```

`RunAll` then runs one more check, `MustBeIgnored`, before the others. It fails when Git does not ignore one of the paths, whether a rule was removed or a `!` rule brings the path back, and it goes on failing after that edit is committed. How the rule is written does not matter, and neither does whether the path exists, so it works on CI too. End a folder with a slash: without it, a folder that is not on disk is taken for a file. Ignore the folder with `secrets/` and not with `secrets/*`: after the second, a rule such as `!secrets/key.txt` brings one file back, and the check, which asks about the folder as a whole, still passes.

In a large repository, or one that several teams share, name the folders you work in:

```csharp
RunAllResult all = git.RunAll(new RunAllOptions { Folders = ["src/Billing/", "tests/Billing/"] });
```

`NoUntrackedFiles`, `NoUnstagedChanges` and `NoTrackedIgnoredFiles` then look only in these folders, and at the files directly in the folders above, such as `Directory.Packages.props` in the root. No other folder is opened, so the run is faster, and a file that another team left behind does not fail your test. The other checks still look at the whole repository. `Message` names the folders, also when everything is healthy. A folder that does not exist throws an `ArgumentException`, because with a typing mistake the checks would look at nothing and pass.

`NoUnstagedChanges` reads line endings and the executable bit as `git status` does, from the `core.autocrlf` and `core.filemode` settings:

- With `core.autocrlf=true`, a file Git checked out with CRLF line endings and saved again unchanged is not a change. A file rewritten with only its line endings changed, CRLF to LF, is listed as modified, as `git status` lists it, although `git diff` shows nothing; `git add` clears it and stages nothing.
- With `core.filemode=false`, which Git for Windows sets in every repository it creates or clones, a file committed as executable is not a change on a file system that has no executable bit.

A file recorded with `git add -N` (intent to add), which `git status` prints as ` A`, is listed as `new (intent to add)`. The message offers `git add` for it and does not suggest discarding it, because Git holds the file with no content and discarding it would empty it. An empty file recorded with `git add -N` is not reported: nothing in the repository marks it as changed, and no content can be lost.

`NoUnstagedChanges` does not support this yet: a tracked file replaced by another type, such as a symlink, which `git status` prints as `typechange`, is not reported.

`NoConflicts` reads only what Git records: a conflict counts as resolved once `git add` has staged the file. It does not search files for conflict markers, so a file staged with `<<<<<<<` still in it passes. Markers left in code usually break the build, but not in a file nothing compiles or reads, such as Markdown.

## Security

The library trusts the repository it checks as much as building it does: the checks are meant to run in the test suite of the repository they check, so that repository is built first, and the build runs its code with your rights. A repository from somewhere untrusted is unsafe to build or to run git in, and pointing `Open` at one trusts it the same way: the library adds no defense of its own.

File names stay untrusted input, because they can come from outside the repository's commits, such as an untracked download or an unpacked archive, and fix lines are run in a shell. So a `Fix:` command takes only shell-safe names: letters, digits, spaces, and `. _ - / + , = @`. A name with anything else, such as `$(...)`, a quote, `;`, or `*`, is listed but left out of every command, and a note after the commands names it to handle by hand. A control or format character in a name, such as a newline or ESC, is printed as an escape (`\n`, `\u{001B}`), so an entry stays on one line. A path longer than 200 characters is shortened in the message and left out of commands, and a message is cut at 16,000 characters. `CheckResult.Files` always holds the raw, whole paths. Fix commands are still suggestions: read one before you run it.

- The library never runs hooks, filter drivers (clean, smudge, process), fsmonitor, or any other command a repository asks for, and it leaves libgit2's repository owner validation (`safe.directory`) switched on.
- libgit2's settings belong to the whole process. A filter your own code registered through LibGit2Sharp (`GlobalSettings.RegisterFilter`) runs during the checks, and owner validation you switched off stays off.

GitAssertions does not look for secrets. Use a secret scanner, such as [gitleaks](https://github.com/gitleaks/gitleaks), as a pre-commit hook, so that it runs before the secret is in the history. If you know which files hold yours, `MustBeIgnored` (see [Checks](#checks)) fails when Git stops ignoring them.

## Build

Four configurations:

- `Debug`: fast inner loop, no analyzers.
- `Debug_Analyzers`: full analyzer set (NET analyzers, Meziantou, Roslynator, VS-Threading, ErrorProne, IDisposableAnalyzers, AsyncFixer), warnings as errors. Work is not done until this builds clean.
- `Release`: optimised, analyzers off. The package is packed from it.
- `Release_Analyzers`: optimised like `Release`, with the analyzer set of `Debug_Analyzers`. CI builds and tests in it, so the tests run against code compiled as the package ships it. To reproduce a CI failure locally, build and test with `-c Release_Analyzers`.

```
dotnet build -c Debug_Analyzers
dotnet test
```

The package is made with `dotnet pack src/GitAssertions -c Release -p:Version=0.3.0 -o <folder>`: the version is given when packing, so no file holds a release number. It holds the library, its XML documentation, and this README, and a `.snupkg` beside it holds the symbols, with SourceLink. A Release build maps source paths to `/_/`, so packing the same commit twice gives the same bytes. CI packs on every run, so a change that breaks packing fails before a release needs it. CodeQL scans the code and the workflows on every push, pull request, and weekly; its findings are alerts in the Security tab, not a failed build.

The check tests are [Verify](https://github.com/VerifyTests/Verify) snapshot tests: each one's whole `CheckResult` sits in a `.verified.txt` file beside its test class, and every healthy scenario of a check shares one, `<Check>.IsHealthy.verified.txt`. A failing test writes a `.received.txt` next to it. Read the difference, and copy it over the verified file only when the change is intended. Verify is pinned exactly to 32.0.0, its last free version; see `Directory.Packages.props`.

Integration tests run the real `git` CLI to set up what libgit2 cannot (`TempRepo.GitAsync`), cut off from your Git config like the rest. The runner is a package of its own, `GitAssertions.Testing` (`src/GitAssertions.Testing`), for any project whose tests build repositories with git; its README says what it does. They are tagged `Category=Integration`, run with every other test, and need git 2.32 or later on `PATH`: a missing or older git fails them, with a message that says to install or update it, and never skips them.

`RandomIgnoreRulesTests` compares the checks with `git ls-files` on random ignore rules. A plain run tries 40 rule sets. After a change to how the checks read ignore rules, run `RandomIgnoreRulesManualTests` too, 2,000 sets in about two minutes on Windows:

```
dotnet test --project tests/GitAssertions.Tests -- --explicit only --filter-class "*RandomIgnoreRulesManualTests"
```

Property tests say what must hold for any input, and [CsCheck](https://github.com/AnthonyLloyd/CsCheck) makes the input, a new one in every run. All of them run by hand. `TrackedNamesManualTests`, `UntrackedFilesManualTests`, `PossibleIgnoreRulesManualTests` and `CheckedFoldersManualTests` compare a shortcut of the library with the longer way that needs none. `MistypedIgnoreRulesManualTests` has git as the judge, and tries ignore rules with a typing error for a minute. Run them after a change to how the checks read ignore rules, find untracked files or name clashes, or are limited to folders:

```
dotnet test --project tests/GitAssertions.Tests -- --explicit only --filter-class "*TrackedNamesManualTests" "*UntrackedFilesManualTests" "*PossibleIgnoreRulesManualTests" "*CheckedFoldersManualTests" "*MistypedIgnoreRulesManualTests"
```

When one fails, CsCheck looks for the smallest input that still fails, and the message holds that input and a seed. The next run can pass, because it tries other input, but the error it found is there, and can be older than your change. The seed repeats the failure, until somebody changes how the test makes its input:

```
dotnet test --project tests/GitAssertions.Tests -e CsCheck_Seed=<seed> -- --explicit only --filter-class "*UntrackedFilesManualTests"
```

`RealRepositoriesManualTests` runs the checks on 21 popular public repositories and compares them with git: on the fresh clone, and after 50 random changes for each seed. It downloads several GB and keeps the machine busy, so it runs only by hand, one repository after another, at low priority. Name a folder for the downloads, on a drive with 20 GB free. They stay there for the next run, and the folder `reports` beside them gets a file for each run. The whole result for each fresh clone, and for a changed one on which git disagrees, is in the log of `GitAssertions.Logging`. In PowerShell, with seeds 1 to 10 instead of 1 to 3:

```
$env:GITASSERTIONS_REAL_REPOSITORIES = "C:\GitAssertions-RealRepositories"
$env:GITASSERTIONS_REAL_REPOSITORIES_SEEDS = "1-10"
dotnet test --project tests/GitAssertions.Tests -c Release --output Detailed -- --explicit only --filter-trait "Category=RealRepositories"
```

For one repository, add `--filter-display-name "*serilog*"`.

Every explicit test is in a class whose name ends in `ManualTests`. Stryker.NET handles explicit tests wrongly, so a run of it leaves these classes out: `--test-case-filter "FullyQualifiedName!~ManualTests"`. It does not run on `GitAssertions.Logging` either, a small helper with a few tests.

Two test projects: `GitAssertions.Tests` builds throwaway repositories and cuts libgit2 off from your Git config, so its results repeat on every machine. `GitAssertions.Architecture.Tests` holds rules about this repository: it runs the checks on this repository itself, writes that run to the log of `GitAssertions.Logging`, and reads your Git config as `git status` does. Stage your changes before you run it: it fails on an untracked file or an unstaged change.

Speed is measured by hand, never on CI, with nothing else running. Both tools generate their repositories under the temp folder with the real `git`, and delete them at the end:

- `GitAssertions.Benchmarks` runs `Open`, each check, and `RunAll` on 200 and 10,000 tracked files with [BenchmarkDotNet](https://benchmarkdotnet.org), warmed up and as the first call of a process. `UnusualRepositoryBenchmarks` measures repositories that are more work, such as a sparse checkout. `RealRepositoryBenchmarks` runs `RunAll` on the clones of `microsoft/vscode` and `dotnet/runtime` that `RealRepositoriesManualTests` made (above), whole and limited to one folder, for about a minute more, and only when `GITASSERTIONS_REAL_REPOSITORIES` names their folder. `GitCliBenchmarks` does the same for a call of `GitCli`, the runner in `GitAssertions.Testing`; on Windows, run it from PowerShell or cmd, because in Git Bash it cannot show the cost of Git for Windows' launcher. Run it before and after a change that is about speed. All of it takes a few minutes; `--filter "*CheckBenchmarks.RunAll*"` runs a part. Each benchmark is repeated only a few times (`Repetitions`), because the drive is never steady, so take only a large difference for a change. It is cut off from your Git config and global ignore file; Git's system-wide config is still read.
- To keep a full run, copy the `.md` reports from `BenchmarkDotNet.Artifacts/results/`, which is ignored, to `benchmarks/GitAssertions.Benchmarks/Results/<date>-<task>/` and commit them. Compare a new run only with one from the same machine, which each report names, and compare the medians.
- `PerformanceManualTests` runs the checks on 100,000 tracked files, and on four other large repositories, and fails when one takes more than 10 s on the first, or 30 s on the others. The tests are explicit, so a plain `dotnet test` lists them as not run. `--output Detailed` prints the times.
- One test of that class has a category of its own, `PerformanceExtreme`, because its checks alone take minutes: a copied repository of 100,000 files, where libgit2 has to read every file again. It has no time limit, and fails when `RunAll` reports a problem that is not there. Run it with the last command below.

```
dotnet run --project benchmarks/GitAssertions.Benchmarks -c Release -- --filter "*"
dotnet test --project tests/GitAssertions.Tests -c Release --output Detailed -- --explicit only --filter-trait "Category=Performance"
dotnet test --project tests/GitAssertions.Tests -c Release --output Detailed -- --explicit only --filter-trait "Category=PerformanceExtreme"
```

## Status

Early development. Version 0.3 is a test package, kept in a local folder feed, not on nuget.org. nuget.org waits for 1.0.

## License

[MIT](https://github.com/MaciekSwiszczowski/GitAssertions.NET/blob/main/LICENSE)
