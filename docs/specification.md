# GitAssertions.NET — Library Spec

## Purpose

GitAssertions.NET (namespace GitAssertions) is a small .NET library for writing Git state tests (architecture-style unit tests) that fail when an AI agent finishes a task and leaves the repository in a broken or messy state. A failing test tells the agent exactly what's wrong, so it can clean up the Git state itself before it finishes.

The library is **read-only**. It inspects the repository and reports what it finds; it never stages, commits, deletes, resets, or changes any file, ref, or setting. A failure message gives a `Fix:` command built from the actual offending paths, ready to paste into a terminal. A path that isn't shell-safe is left out of the command, and when no listed path is shell-safe the command is left out and the message says to handle the paths by hand (see [Shell-safe paths](#shell-safe-paths)). Fix commands are suggestions: read them before running them. Running one is always the caller's decision (see [Security](#security)).

## Scope

Version 1 (v1) was a two-day build done with agents, released as 0.1; it is not 1.0, the first release on nuget.org. The phases after it in [tasks.md](tasks.md) add integration tests with real Git, accurate messages, security, a test package, the tasks before 1.0, and nice-to-have features, and tasks.md tracks which are done. Version 0.3, the release of the test package, is kept in a local folder feed, not on nuget.org (see [Packaging](#packaging)).

- **Version 1:** NoUntrackedFiles, NoUnstagedChanges, NoConflicts, NoOperationInProgress, NoTrackedIgnoredFiles, and a plain RunAll with no options (no check can be turned off).
- **Added since:** the options of `RunAll` with MustBeIgnored, NoNameClashes, and a [log of every run](#run-log) in a package of its own.
- **Later:** a name of its own in NoOperationInProgress for the rarest operation left (`git am`), a `typechange` entry kind for NoUnstagedChanges (a tracked file replaced by another type, such as a symlink), NoMixedStaging (a narrower check than NoUnstagedChanges, which also reports a file changed again after it was staged; its own method, left out of the default `RunAll` so no file prints twice), NotDetachedHead, OnExpectedBranch, NoStaleIndexLock, more configuration (allow-lists, expected branch), and publishing the package on nuget.org, which waits for 1.0 (see [Packaging](#packaging)).

Test scenarios that depend on a later feature (allow-listed paths) are marked *(later)* below.

## Goals

- Readable, one-line assertions per rule.
- No external git.exe processes in the library at runtime. Everything the library does runs in-process through LibGit2Sharp (libgit2). This rule applies to the shipped library only; the integration tests deliberately call the git CLI to set up scenarios.
- Safe on build machines: no background processes and no leaked file handles.
- Clear failure messages that list the offending files and suggest a fix.

## Non-goals

- Hooks, sparse checkout, worktrees and other advanced Git features.
- Full parity with every edge case of the git CLI.
- A check for staged changes that are not committed. An agent is expected to stage its work and leave the commit to a person, so a staged change is the healthy end of a task, not a broken state.
- Finding secrets: a check for keys or passwords in files, or for secret files by name. Secret scanners such as gitleaks do that.
- Defending against a hostile repository, one whose commits or `.git` folder were written to attack the library: it trusts the repository it checks as much as building it does (see [Untrusted repositories and libgit2](#untrusted-repositories-and-libgit2)).

## Technology

- .NET with the LibGit2Sharp NuGet package (includes the native libgit2 binaries).
- No C++ layer. A thin C# facade over LibGit2Sharp is enough.

## Packaging

The library is one NuGet package, `GitAssertions`, made from `src/GitAssertions/GitAssertions.csproj`. The git CLI runner of its tests is a second package, [GitAssertions.Testing](#gitassertionstesting), and a log of every run a third, [GitAssertions.Logging](#gitassertionslogging).

- **Target.** `net11.0`, so a project that installs the package targets .NET 11 or later. .NET 11 is supported until November 2028, as long as .NET 10, the LTS release (https://learn.microsoft.com/dotnet/core/releases-and-support). LibGit2Sharp 0.32.0 ships `net8.0` assemblies, so it sets no limit.
- **Metadata.** In the `.csproj`: the ID `GitAssertions`, a description, the tags, the MIT license expression (as in `LICENSE`), the repository URL, and `README.md` as the package readme. The package holds no other file of the repository, so the README links to the spec, the task list, and the license by absolute GitHub URL, never by relative path. The version is not in any file: it is given when packing (`-p:Version=0.3.0`), so no file holds a release number.
- **Dependency.** LibGit2Sharp, at the version `Directory.Packages.props` holds (0.32.0), which NuGet reads as 0.32.0 or later. It brings the native libgit2 library. A project that uses LibGit2Sharp too gets one shared version, and the native library's file name is fixed for each version.
- **Documentation.** The XML documentation file is part of the package, so the doc comments show in a consumer's IDE. Warnings are errors, so a public member without a comment (CS1591) or a comment with a wrong `cref` (CS1574) fails the build.
- **Symbols.** SourceLink, which the .NET SDK includes for GitHub repositories, writes the commit and the repository into the PDB. The symbols go in a `.snupkg` beside the package, and the PDB embeds the sources of files Git does not track. A Release build, and a CI build, map source paths to `/_/` (`ContinuousIntegrationBuild`), so packing the same commit twice gives the same bytes. The package has no author signature (see [Supply chain](#supply-chain)).
- **CI.** The `pack` job of `ci.yml` runs `dotnet pack` on every run, in Release, with the placeholder version `0.0.0-ci`, and keeps nothing. Warnings are errors there too, so a bad metadata field fails it.
- **Release.** Version 0.3 is for private testing, so it goes to no public feed: nothing to unlist later, and no API key to keep. The package is on nuget.org from 1.0 (see [Supply chain](#supply-chain), Publishing to NuGet). A release is the release commit tagged `v0.3.0` and packed from that commit, with `dotnet pack src/GitAssertions -c Release -p:Version=0.3.0 -o <folder>`. A version is packed once: NuGet keeps the first package of a version in its global cache on every machine, so a changed package under the same version is never seen, and a fix ships as 0.3.1.
- **Consumers of the local package.** Each project that tests it commits the `.nupkg` (not the `.snupkg`) in a folder of its own, `nuget-local/`, and names that folder in a `nuget.config` at its root, so its GitHub build restores it with no credentials, as a build on a developer's machine does. Package source mapping takes `GitAssertions` from that folder only, so a package of the same name published on nuget.org later is never restored in its place:

  ```xml
  <configuration>
    <packageSources>
      <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
      <add key="local" value="nuget-local" />
    </packageSources>
    <packageSourceMapping>
      <packageSource key="nuget.org">
        <package pattern="*" />
      </packageSource>
      <packageSource key="local">
        <package pattern="GitAssertions" />
      </packageSource>
    </packageSourceMapping>
  </configuration>
  ```

  The folder is not `packages/`: the .NET `.gitignore` template ignores `**/[Pp]ackages/*` and `*.nupkg`, so a package there would need `git add -f`, and NoTrackedIgnoredFiles would then fail in that project. The project's `.gitignore` gets `!nuget-local/*.nupkg` after the `*.nupkg` rule instead, and `git check-ignore nuget-local/<package>.nupkg` prints nothing and exits 1. (With `-v` it prints the `!` rule that matches, so leave `-v` off.)

### GitAssertions.Testing

A second package, `GitAssertions.Testing`, made from `src/GitAssertions.Testing/GitAssertions.Testing.csproj`, holds the git CLI runner the integration tests build repositories with (`GitCli`, see [Test tooling](#test-tooling)), so that another project whose tests build repositories with git uses the same runner instead of writing its own. Its isolation and process handling are then written, tested and fixed in one place.

- **Public API.** `GitCli.RunAsync` runs git with a list of arguments and returns what git wrote to standard output, and throws when git fails; `GitCli.RunLineAsync` runs one argument line as written and returns a `GitRun` (the exit code and both outputs) without throwing on a failing command. Each call takes a `GitSignature` (a name, an email and a date), which git uses as the author and the committer of any commit the call makes, and the caller's cancellation token. `RunAsync` takes a timeout too, 15 seconds by default.
- **Which git runs.** The `git` on `PATH`, which must be 2.32 or later. On Windows that is usually a small launcher, `Git\cmd\git.exe`, which starts the real git and waits for it, so every call pays for two processes. There `GitCli` asks that git for its [`--exec-path`](https://git-scm.com/docs/git#Documentation/git.txt---exec-pathltpathgt) once in each process, and starts the `git.exe` in that folder from then on. It is the same git, and sets up the same environment as the launcher, except that a `bin` folder in the user's home comes before git's own folders on `PATH`. The real git sets it up only when `MSYSTEM` is not set, so `GitCli` removes an inherited one. When the exec path holds no `git.exe`, and on Linux and macOS, `GitCli` starts the `git` on `PATH`.
- **Dependencies.** CliWrap only. Neither LibGit2Sharp, so a history built with git stays independent of the libgit2 that reads it, nor a test framework: the caller passes its own cancellation token.
- **Target, metadata, documentation, symbols, and CI** as for `GitAssertions`, with a README of its own, `src/GitAssertions.Testing/README.md`. The `pack` job packs it too.
- **Release.** Its version is its own, starting at 0.1.0, packed from a release commit with `dotnet pack src/GitAssertions.Testing -c Release -p:Version=0.1.0 -o <folder>`, once per version, as above. A consumer commits its `.nupkg` in `nuget-local/` beside `GitAssertions`'s, and names it in the same `packageSource` of its `nuget.config` with a second line, `<package pattern="GitAssertions.Testing" />`: a pattern without a `*` matches one ID only.

### GitAssertions.Logging

A third package, `GitAssertions.Logging`, made from `src/GitAssertions.Logging/GitAssertions.Logging.csproj`, runs `RunAll` and writes every run to a log on the machine (see [Run log](#run-log)). It is a package of its own so that `GitAssertions` depends on no logger and writes nothing.

- **Dependencies.** `GitAssertions`, LibGit2Sharp, which reads the branch, and Serilog.Sinks.File, which writes the file and brings Serilog. A project that uses Serilog too gets one shared version. Its own logger is left alone: the package never touches the static `Log.Logger`.
- **Target, metadata, documentation, symbols, and CI** as for `GitAssertions`, with a README of its own, `src/GitAssertions.Logging/README.md`. The `pack` job packs it too.
- **Release.** Together with `GitAssertions` and under the same version, `dotnet pack src/GitAssertions.Logging -c Release -p:Version=0.4.0 -o <folder>`: the version given when packing is also the version of `GitAssertions` that the package asks for. A consumer names it in its `nuget.config` with a line of its own, `<package pattern="GitAssertions.Logging" />`.

## Public API

- `GitAssert.Open(string repoPath)` checks that the path is a repository root and returns a `GitAssert` that keeps the path. It holds no `Repository` handle: each call, of a check or of `RunAll`, opens the repository, reads it, and disposes it before returning. So `GitAssert` is not disposable, an instance may be stored and shared between tests running in parallel, and the repository folder can be deleted as soon as a call returns.
- `Open` throws `ArgumentException` for a path that is not a repository root, and for a bare repository, which has no working tree for the checks to read.
- No LibGit2Sharp type reaches the caller, exceptions included: a LibGit2Sharp exception from `Open` or a check is re-thrown as `InvalidOperationException` with the same message and no inner exception.
- Each check returns a `CheckResult` with `Rule` (the check's name, e.g. `NoUntrackedFiles`), `IsHealthy`, a short `Message`, and the list of `Files`. `Files` holds every offending path, sorted ordinally and never truncated; a healthy result has an empty `Files` list.
- Works with any test framework, e.g.

  ```csharp
  var git = GitAssert.Open(repoPath);
  var result = git.NoUntrackedFiles();
  Assert.True(result.IsHealthy, result.Message);
  ```

- `git.RunAll()` runs every check, one after another, and returns a `RunAllResult`. Each check gives the answer it gives when it is called by itself, but the work they have in common is done once (see [One repository for all checks](#one-repository-for-all-checks)):
  - `Results`: one `CheckResult` per check, in a fixed order (the order of the Checks list below), healthy ones included.
  - `Failures`: the entries of `Results` where `IsHealthy` is false.
  - `IsHealthy`: true only when every check is healthy.
  - `Message`: as defined under [RunAll message](#runall-message); two broken rules produce two message blocks.
  - `TrackedFileCount`: an `int`, the number of paths in the index. A conflicted file has up to three entries there and counts once. Untracked files are not in the number, and a skipped check does not change it. It is not the number of files checked, because each check looks at a different set.
  - `Duration`: a `TimeSpan`, the time of the whole call, with opening and closing the repository.
- With the last two a test can log every run, healthy ones too, and show that the checks looked at the repository and what they cost. The library writes no log itself; [GitAssertions.Logging](#run-log) does. `Message` holds neither number: it is the text of a failure, and a time in it would make every run differ. A `CheckResult` has neither: in `RunAll` the checks share work, so the first one that needs it would seem slow.
- A failing check does not stop `RunAll`: the checks after it still run. A check that throws does: `RunAll` throws the same exception, and the checks after it do not run. Stopping is deliberate: a repository that one check cannot read usually fails the others too, so going on would only repeat the error, and each check could first spend its own time failing, which on a large or broken working tree is slow.
- `git.RunAll(RunAllOptions options)` does the same, but leaves out the checks that `Skip` lists:

  ```csharp
  var all = git.RunAll(new RunAllOptions { Skip = [GitCheck.NoConflicts] });
  ```

  - `GitCheck` is an enum with a member for every check that has a method, named like the method, so a typo does not compile.
  - A skipped check does not run, and work that only skipped checks need is not done. `Results` and `Failures` leave it out, and `Message` names it, healthy or not, so a skip is never silent.
  - The order of the checks stays the fixed one, whatever the order in `Skip`, and a check listed twice is skipped once.
  - When every check is skipped, none failed: the result is healthy, `Results` is empty, and `Message` says that no check ran. The repository is still opened, and its index read for `TrackedFileCount`, so one that cannot be read throws.
  - `Skip` belongs to `RunAll`. A check that is called by itself always runs.
- `MustBeIgnored`, another option, lists paths that Git must go on ignoring. When it lists any, `RunAll` runs one more check, [MustBeIgnored](#mustbeignored), before all others:

  ```csharp
  var all = git.RunAll(new RunAllOptions { MustBeIgnored = ["secrets/", ".env"] });
  ```

  - It guards `.gitignore`: an agent that removes a rule to get a file in, or by mistake, makes the check fail.
  - Its result is the first in `Results`, so its message comes before the one of NoUntrackedFiles, which offers to add the files that nothing ignores any more.
  - It has no method of its own and no `GitCheck` member: an owner who does not want it leaves the option empty. `Skip` does not change it.
- `Folders`, the third option, limits the run to parts of the repository, for a large one or one that several teams share:

  ```csharp
  var all = git.RunAll(new RunAllOptions { Folders = ["src/Billing/", "tests/Billing/"] });
  ```

  - NoUntrackedFiles, NoUnstagedChanges and NoTrackedIgnoredFiles look only in these folders, and at the files directly in a folder above one: here those in `src/`, in `tests/` and in the root, but not those in `src/Shipping/`. Whoever works in `src/Billing/` edits a file such as `Directory.Packages.props` too. No other folder is opened.
  - The other checks look at the whole repository, whatever the option says. They read little, and an unresolved conflict or an unfinished merge blocks every commit, wherever it is.
  - The rules in the `.gitignore` files above a folder count in it, as in Git. When a rule ignores a folder that holds a named one, NoTrackedIgnoredFiles reports that folder whole, because the commands in its message take all of it.
  - `Message` names the folders and the checks that looked only there, healthy or not, so a limited run never passes for a full one. `TrackedFileCount` is still that of the repository.
  - A path is written with `/`, on Windows too, and the slash at its end can be left out. Its characters have no special meaning, so `app/[id]/` is the folder of that name.
  - A folder that is neither on disk nor in the index throws an `ArgumentException`, also when every check is skipped. With a typing mistake in it, the checks would look at nothing and pass. A folder that somebody deleted is still in the index, and its files are reported.
  - `RunAll` does not find the folders with changes by itself, because nothing in Git's data says where an unstaged or untracked file is.
- Later: options for allow-lists and the expected branch.

## Run log

`LoggedGitAssert.RunAll(repoPath)`, in the package [GitAssertions.Logging](#gitassertionslogging), does what `GitAssert.Open(repoPath).RunAll()` does, and writes the run to a log. A second overload takes `RunAllOptions`. It returns the same `RunAllResult` and throws the same exceptions.

- **Where.** `GitAssertions/runs-<yyyyMMdd>.log` in the user's local app data: `%LOCALAPPDATA%` on Windows, `~/.local/share` on Linux, `~/Library/Application Support` on macOS. There is no option for the folder: one place for every repository is the point. WSL has a home of its own, so its runs are in a log of their own.
- **How long.** A new file every day, by the local date. A file is deleted 62 days after its day, when the next run writes to the log.
- **Many at once.** Tests in one process, and test processes beside each other, write to the same file, one entry at a time. The file is locked with a named mutex, which on Linux and macOS reaches only the processes of one shell session, so entries of two terminals there can collide.
- **Entries.** Each run writes `started` before it opens the repository, and `finished` or `failed` at the end, with the same `RunId`. An entry is on disk as soon as it is written. So a `started` with no second entry means that the process ended during the run, by a crash in native code or because someone stopped it, or that the run hangs. A null or blank `repoPath`, or null options, throws before the run starts and writes nothing.

  | Field | What it holds | In |
  |---|---|---|
  | `Time` | When the entry was written, local time with its offset | all |
  | `Event` | `started`, `finished`, or `failed` | all |
  | `RunId` | Eight characters that the entries of one run share | all |
  | `Repo` | The full path of the repository, with no slash at the end | all |
  | `Branch` | The branch that is checked out, `detached at <sha>` without one, or `unknown: <why>` when it cannot be read | `finished`, `failed` |
  | `Healthy` | `RunAllResult.IsHealthy` | `finished` |
  | `DurationMs` | The time of `Open` and `RunAll` together | `finished`, `failed` |
  | `AllocatedKB` | The managed memory that both allocated, freed or not. It is counted for the thread of the run, so tests beside it do not change it. The native memory of libgit2 is not in it. | `finished`, `failed` |
  | `TrackedFiles` | `RunAllResult.TrackedFileCount` | `finished` |
  | `Version` | The version of `GitAssertions`, with the commit it was built from | all |
  | `Files` | For each failing check its `CheckResult.Files`, never shortened | `finished` |
  | `Report` | `RunAllResult.Message`, as a list of its lines | `finished` |
  | `Exception` | The exception with its stack trace, as a list of its lines | `failed` |

- **Format.** Indented JSON objects, one after another. That is no single JSON document: a program reads the file as a sequence of values, in .NET with `AllowMultipleValues` of `JsonReaderOptions`. `Report` and `Exception` are lists so that a person can read them: in one string, every line break would be a `\n`.
- **It never decides a test.** When the log cannot be written, such as on a full disk, the run goes on and returns its result, and nothing says that the entry is missing.
- **What it reveals.** Paths and file names, as the messages do (see [Information in messages](#information-in-messages)), and never the content of a file. The log stays on the machine.

## Checks

Every check is tested against a throwaway repository in a temp folder that is deleted afterwards. A unit test sets it up in-process: `Repository.Init`, an initial commit unless the scenario needs a repository with no commits, then the scenario; the repository is disposed before the folder is deleted. A script scenario sets it up with the real git CLI (see [Test tooling](#test-tooling)). Each check has a healthy test, at least one failing test, and edge cases.

Each check's "Fix" below is the suggestion printed in its failure message, not something the library does. The exact v1 message for each check is under [Failure messages](#failure-messages).

1. **NoUntrackedFiles**: no untracked files that aren't ignored. Detect: the files that [one walk over the working tree](#one-walk-over-the-working-tree) finds untracked.
   - Fix: `git add` the files if they belong, or add them to .gitignore, which the message says to do for any file with a password or a key in it. A last sentence says that they can be deleted if they are not needed, that deleting cannot be undone, and that an agent may need a person to confirm it. It gives no command (see [Common format](#common-format)).
   - Tests: clean repo passes; a repository with no commits passes; new file in root fails and lists its path; new file in a nested untracked folder fails and lists the file (not just the folder); file matching .gitignore passes; new file in a folder that a `!` rule brings back fails, with the rule in the same `.gitignore` or in a nested one; new file in an ignored folder passes even when a `!` rule matches it and the folder holds a tracked file; empty folders pass; edits, deletes, and staged new files pass (NoUnstagedChanges reports the edits and deletes); a file moved without `git mv` lists its new path, as `git status` does; on Windows, a file or folder whose name differs from the index in letter case only passes, and one that differs in the case of an accented letter fails, as in `git status`; a new file is listed when the Git data is outside the working folder; a file in the folder of a submodule that was never fetched passes, and a new file in a folder with a `.git` of its own whose files the index holds fails (both real Git, as scripts); allow-listed path passes *(later)*.
2. **NoUnstagedChanges**: no modified or deleted files left unstaged. Detect with `ModifiedInWorkdir`, `DeletedFromWorkdir`, from the same [walk](#one-walk-over-the-working-tree). The check reports what `git status` reports, so a file moved without `git mv` is its old path, deleted (its new path is untracked, for NoUntrackedFiles), and a change of line endings only is reported when `git status` reports it. A tracked file replaced by another type, such as a symlink, which `git status` prints as `typechange`, is not reported in v1 (later). A file recorded with `git add -N` (intent to add), which `git status` prints as ` A` and lists as `new file`, is a kind of its own, `new (intent to add)`. LibGit2Sharp does not expose the intent-to-add flag, so the file is recognized by its state: not in HEAD, the empty blob in the index, and changed in the working tree. An empty file staged with a plain `git add` and written afterwards (`AM`) has the same state, and gets the same kind. A known gap, accepted: an empty file recorded with `git add -N` matches the empty blob in the index, so nothing marks it as changed, and the check passes it where `git status` prints ` A`; no content can be lost.
   - Fix: `git add <file>` to stage the change. A last sentence says that the changes can be discarded if they are not needed, that discarding cannot be undone, and that an agent may need a person to confirm it. It gives no command (see [Common format](#common-format)). The sentence is left out when every entry is an intent-to-add file: the index holds it with no content, so discarding it would empty it and leave it ` A`.
   - Tests: clean repo passes; a repository with no commits passes; edited tracked file fails; deleted tracked file fails; a file moved without `git mv` lists the old path as deleted; a file staged and then edited again fails as modified (`MM`, `AM`), and one staged and then deleted fails as deleted (`AD`); line-ending-only change with autocrlf set behaves as documented (set up with LibGit2Sharp, and checked against the real git CLI as scripts, with `.gitattributes` and `core.autocrlf=input` too); file mode change on Windows does not fail; an unresolved conflict passes (NoConflicts reports it); a file recorded with `git add -N` fails as `new (intent to add)` and is offered `git add` and no discard sentence (real Git, as a script); the same file next to an edited tracked file is listed with it, and the discard sentence is printed, because the edited file can be discarded (real Git, as a script); an empty file staged and then written fails as `new (intent to add)` too, also in a repository with no commits; a committed empty file that was written fails as `modified` and still gets the discard sentence, because HEAD holds it; an empty file recorded with `git add -N` passes, the known gap above (real Git, as a script, with the disagreement between git's block and the `RunAll` result recorded in its comment).
3. **NoMixedStaging** *(later)*: no file both staged and changed again. Narrower than NoUnstagedChanges, which reports these files too, and the only check for someone who keeps other unstaged edits on purpose. Called on its own, not part of the default `RunAll`.
   - Fix: `git add <file>` to stage the latest version, then commit.
   - Tests: staged-only file passes this check; unstaged-only file passes this check; staged then edited again fails; staged then deleted from disk fails.
4. **NoConflicts**: no conflicted entries. Ask `repo.Index.IsFullyMerged` first, because listing the conflicts reads every entry of the index, also when there are none. Only when there are some, list them with `repo.Index.Conflicts`: the paths that still hold conflict stages in the index, as `git ls-files -u` lists them. The check reads the index only, so a file staged with conflict markers left in it passes.
   - Fix: resolve the conflicts in the file, then `git add <file>`, which also stages a deletion when the resolution was to delete it; then finish the operation (see NoOperationInProgress).
   - Tests: clean repo passes; repository with no commits passes; merge of two branches editing the same line fails and lists the file; conflict resolved and staged passes; delete/modify conflict fails; add/add conflict (both branches created the same file) fails; binary-file conflict fails.
5. **NoOperationInProgress**: no unfinished merge, rebase, cherry-pick, revert, or bisect. Detect with `repo.Info.CurrentOperation`.
   - Fix: `git -c core.editor=true <operation> --continue` once any conflicts are resolved and staged (an operation can stop with none), where `<operation>` is merge, rebase, cherry-pick, or revert; `git bisect reset` for a bisect. A last sentence says that the operation can be aborted if it is not wanted, what aborting throws away, and that an agent may need a person to confirm it. It gives no command (see [Common format](#common-format)).
   - Tests: clean repo passes; a repository with no commits passes; conflicting merge left open fails and names "merge"; conflicting rebase left open fails and names "rebase"; conflicting cherry-pick left open fails and names "cherry-pick"; conflicting revert left open fails and names "revert"; a cherry-pick or revert of several commits fails and names "cherry-pick" or "revert"; a bisect fails and names "bisect"; a merge stopped before its commit (`git merge --no-commit`) fails and names "merge"; a rebase stopped with no conflict, after a failing `--exec` command, fails and names "rebase" (an `edit` step leaves the same state, and needs an edited list of rebase steps, which the script runner cannot pass); a conflicting rebase aborted with LibGit2Sharp's `Rebase.Abort()` passes; a conflicting merge aborted with `git merge --abort` passes (real Git, because LibGit2Sharp has no merge abort); the offered command finishes a resolved merge, rebase, cherry-pick, and revert with real Git in a repository whose own editor fails.
6. **NotDetachedHead**: HEAD points to a branch. Detect with `repo.Info.IsHeadDetached`.
   - Fix: `git switch <branch>` (create one with `git switch -c` if the commits must be kept).
   - Tests: on a branch passes; checkout of a commit SHA fails and the message shows the SHA; fresh repo with no commits (unborn HEAD) passes.
7. **NoStaleIndexLock**: no `.git/index.lock` left behind.
   - Fix: make sure no Git process is running, then delete `.git/index.lock`.
   - Tests: no lock passes; empty `index.lock` file fails; lock in a worktree or submodule .git path is out of scope and documented.
8. **OnExpectedBranch**: HEAD is on the configured branch (optional).
   - Fix: `git switch <expected-branch>`.
   - Tests: matching branch passes; other branch fails and shows both names; not configured means the check is skipped; detached HEAD fails with a clear message.
9. **NoTrackedIgnoredFiles**: no tracked files that match ignore rules. Detect: ask `repo.Ignore.IsPathIgnored` about the tracked files that [a rule may ignore](#which-tracked-files-a-rule-may-ignore), and about the folders above them (see [Ignore rules](#ignore-rules)). The check reads every ignore source that `git ls-files -i -c --exclude-standard` reads: the repository's `.gitignore` files, `.git/info/exclude`, and the file named by `core.excludesFile`.
   - Fix: it depends on whether HEAD holds the file.
     - A file that is only staged: `git rm --cached <file>` (the file stays on disk), then commit. Nobody else has it, so this harms nobody.
     - A committed file: the message gives a command that shows which rule matches, because libgit2 does not report it. Then it says how to keep the file, with a `!` rule, and how to stop tracking it. Often the rule is wrong and not the file, such as `[Dd]ebug/` for the source folder `src/Debug/`. Stopping is said in words only, because the next pull deletes the file from everyone else's disk.
   - Tests: a repository with no commits passes; tracked file not ignored passes; file committed before the ignore rule was added fails; file force-added with `git add -f` fails; an ignored file deleted from disk only fails; bin/ and obj/ folder content fails and is grouped by folder; negated rule (`!keep.txt`) passes; file in a folder that a `!` rule brings back passes, with the rule in the same `.gitignore` or in a nested one, and fails when a deeper `.gitignore` ignores it again; a file that the rule below a mistyped one ignores fails; a file that is staged and not committed is offered `git rm --cached` (also with real Git, as a script), a committed one is not, and with both in one result each gets its own advice; a file whose name cannot go into a rule as it is gets the advice without the rule; following the advice to keep a folder makes the check pass; the offered `git check-ignore` names the rule of a folder that is gone from disk; with `bin/*` and `!bin/keep.txt`, a tracked `bin/keep.txt` passes and a tracked `bin/app.dll` fails as an entry of its own, not grouped, because the folder itself is not ignored.
10. **MustBeIgnored**: every path that the option of that name lists is ignored. It runs only in `RunAll`, and only when the option lists a path. Detect: ask `repo.Ignore.IsPathIgnored` about the path and the folders above it (see [Ignore rules](#ignore-rules)).
   - The check looks at the result and not at the edit. So it finds a removed rule, a deleted `.gitignore` and a new `!` rule alike, goes on failing after the edit is committed, and accepts another rule that ignores the same path. The path does not have to exist, so CI, where the folder is missing, gives the same answer.
   - A path that ends with a slash is a folder, and the check asks about a made-up file in it. So `secrets/*` with `!secrets/readme.md` passes, and `secrets/*.key` alone fails. A known gap, accepted: `secrets/*` with `!secrets/key.txt` passes too, because the check cannot tell which exception is meant. It fails when the option lists `secrets/key.txt` as well, and the rule `secrets/` has no such gap, because in Git nothing brings back a file whose folder is ignored. A folder written without the slash is read as a file when it is not on disk, and the rule `secrets/` does not match a file.
   - Every ignore source counts, as in NoTrackedIgnoredFiles, so a rule in the global ignore file of one machine is enough there and not on CI.
   - Whether a file is tracked does not matter here: NoTrackedIgnoredFiles reports a tracked file that a rule ignores.
   - Fix: ignore the path again. The message gives no command, because the right edit depends on what changed.
   - Tests: passes with the rule in place and nothing on disk, with the rule written in another way, and with one file of the folder brought back; fails when the rule is removed, also when the folder is not on disk and when its files are committed already; fails when a `!` rule brings the path back, also one that libgit2 drops; fails when the only rule has a typing error at its end, and passes when such a rule stands beside the right one; fails with every other check skipped; two paths are listed in one result; a blank path throws.

11. **NoNameClashes**: no names in one folder that differ only in letter case. Linux keeps them apart. Windows, and macOS by default, take them for one. Detect: compare the names in the index, and those of the folders above them, with `OrdinalIgnoreCase`.
   - Three kinds fail:
     - Two files, `Notes.txt` and `notes.txt`. On Windows one of them is missing, and Git shows a change that nobody made.
     - A file `Docs` and a folder `docs/`. On Windows one of them is missing, and Git shows its files as deleted.
     - One folder in two spellings, `Src/` and `src/`. On Windows the files of both are in one folder, and Git says nothing on any system. This fails even when nobody uses Windows, because such names confuse people.
   - The check reads the index alone, never the disk or `core.ignorecase`, so every system gives the same answer, and the developer on Linux who adds such a name sees it. It ignores the case of every letter, as Windows does, and not only of A to Z, as Git does.
   - It is in `RunAll` by default, because whoever makes the mistake on Linux sees nothing wrong and would never switch it on. A team without Windows and macOS can skip it.
   - All spellings of one name are one entry. Below two spellings of a folder nothing is compared or listed, so `Src/a.txt` and `src/a.txt` show up as the two folders. `Files` holds every spelling, a folder with a slash at the end.
   - A conflicted file is in the index up to three times in one spelling, which is no clash.
   - Fix: rename a file or a folder, or move the files of one folder to the other (see [its message](#nonameclashes)).
   - Tests: a repository with no commits passes; the same name in two folders passes, whatever its case; a conflicted file passes; two files, a file and a folder, two spellings of a folder, and all three at once fail; two names with a letter outside ASCII fail; three spellings are one entry; a file that both spellings of a folder hold is not offered `git mv`; a file whose subfolder is missing in the other spelling is not the example; a name that is not shell-safe is listed without a command; the offered commands, run with real Git, end the clash and lose no file.

Cross-cutting tests: `RunAll` reports every failing check at once (two broken rules give two `Failures` and two message blocks in `Message`, and the checks after them still run); a clean repo makes `RunAll` healthy, and so does a repository with no commits; `RunAll` does not repeat each check's own scenarios, apart from that one; a skipped check does not run and the message names it, with the checks that ran healthy, with one of them failing, and with every check skipped; every check that `GitAssert` has a method for has a `GitCheck` member, and that member skips that check; a check gives the same answer by itself and in `RunAll`, on every repository that the tests of the checks and the scripts build; no check adds a file to `.git` or removes one; no repo handle outlives a check (the temp folder can be deleted on Windows right after a check, with nothing disposed); a path that isn't a repository throws a clear error.

### Ignore rules

NoUntrackedFiles, NoTrackedIgnoredFiles and MustBeIgnored read ignore rules as Git does, where libgit2 differs in three ways:

- **Dropped `!` rules.** libgit2 throws a `!` rule without a wildcard away when it finds no earlier rule in the same file that the rule negates. It overlooks earlier rules such as `[Bb]in/`, and never looks in another file, so `!/tools/bin/` after `[Bb]in/` does nothing, and neither does `!packages/` in a nested `.gitignore` ([libgit2 issue 7284](https://github.com/libgit2/libgit2/issues/7284)). The checks give such rules back: from the first `!` rule on, every rule is added again in memory, in Git's order of precedence, the root `.gitignore` first. They cannot add the dropped ones alone, because a rule in memory beats every file, so a later or deeper rule that ignores the path again would lose. This goes away once LibGit2Sharp ships a libgit2 that keeps the rules.
- **Files below an ignored folder.** In Git nothing brings back a file whose folder is ignored. libgit2 lets a `!` rule do it, so whoever asks it about one file asks about the folders above it too. The [walk](#one-walk-over-the-working-tree) enters an ignored folder that holds a tracked file, so NoUntrackedFiles asks too.
- **Rules with a typing error at the end.** To Git, a rule that ends in a backslash matches nothing, and a tab, a vertical tab or a form feed is part of the name. So neither `secrets\` nor `secrets/` and a tab ignores the folder. libgit2 reads another rule from the line:

  | `.gitignore` | libgit2 |
  |---|---|
  | `secrets\` with a CRLF line break, or as the last line without a line break; `secrets\/` | ignores `secrets/` |
  | `secrets/` and a tab, a vertical tab or a form feed | ignores `secrets/` |
  | `secrets\` with an LF line break, and `logs/` on the next line | loses the rule `logs/` |

  When a `.gitignore` holds such a rule, the checks add rules in memory: first a `!` rule for what libgit2 takes for ignored by mistake, and then every rule of every `.gitignore` but the broken ones, in Git's order. A broken rule is not added, because in memory it would swallow the next one. `secrets\\`, where the first backslash makes the second one plain, and a backslash before a space at the end are valid rules, and stay as they are.

Not covered: a dropped `!` rule in `.git/info/exclude` or in the file `core.excludesFile` names stays dropped, and a new `.gitignore` gets its dropped rules back only once it is in the index. Until then NoUntrackedFiles reports that file itself. The same holds for a rule with a typing error. Where a `.gitignore` holds one, and `.git/info/exclude` or the file `core.excludesFile` names has the same rule typed right, the path reads as not ignored, because the `!` rule in memory beats those files too. On Linux, a file whose name ends in a tab, as such a rule does, is not taken for ignored.

### One walk over the working tree

libgit2 goes through the working tree once and compares it with the index, as `git status` does. That is most of the time of `RunAll` on a large repository, so every check takes its part from the one answer:

| The walk finds | Used by |
|---|---|
| a file that is neither tracked nor ignored | NoUntrackedFiles, which reports it |
| a tracked file that is edited or deleted | NoUnstagedChanges, which reports it |
| a `.gitignore` that is not in the index | NoTrackedIgnoredFiles, because Git reads its rules all the same |
| an ignored file or folder | the walk itself, when a `!` rule may bring it back |

One class does this, `WorkingTreeWalk`, and `UntrackedFiles` corrects its answer where libgit2 reads a rule differently from Git. A test of this repository (`OneWalkTests`) fails when any other class of the library asks libgit2 for a status.

- **Dropped `!` rules.** Each rule given back in memory makes every question to libgit2 dearer, so the walk runs without them. A dropped `!` rule can only make libgit2 ignore too much, so only what the walk ignored is asked about again, with the rules in memory, and of that only a path whose last name is the last name in a `!` rule: `!/tools/bin/` can bring back nothing that is not called `bin`. That is little, even in a repository with thousands of ignored files beside its sources. When a rule brings one of these back, libgit2 looks into that file or folder alone, with the rules in memory.
- **Ignored paths that libgit2 leaves out.** An ignored folder is one entry in its answer. But it walks into an ignored folder that holds a tracked file, and says nothing about the ignored files there. It takes the root for such a folder too, when a rule such as `*` matches it. So the folders of the tracked files and the names in the root are asked about as well, when a `!` rule has their name.
- **Rules with a typing error.** With [such a rule](#ignore-rules), libgit2 can also ignore too little, so nothing in its answer is sure. Then it goes through everything a second time, with the rules in memory.
- **Named folders.** With the option `Folders`, the walk goes only through the named folders and looks at the files directly above them. Everything else here holds for that part.
- **A folder with a wildcard in its name.** libgit2 reads the paths it is told to look at as patterns, but only to choose which repositories and ignored folders it reports. So it would miss a repository in `app/[id]/`. The pattern `.` beside the paths lets every folder through, and it still walks only where it is told to.
- **Folders with a repository in them.** A submodule is one entry, `lib/`. When it was never fetched, its folder is a plain one, and what is in it still belongs to the submodule. A folder with a `.git` of its own whose files the index holds is not a submodule, so its untracked files are listed. Any other repository in the working tree is one untracked entry, `lib/`.
- **A stale index.** The index of a copied repository does not know the files on disk, so libgit2 reads every tracked file, at 1 to 2 ms each. The same happens when Linux opens a repository in a Windows folder, as WSL does under `/mnt/c`, and reading a file takes much longer there. Each of the three checks pays that when it is called by itself, and `RunAll` pays it once. `git status`, run once, repairs the index for the system it runs on.

Not covered: a repository in the working tree that holds nothing but its `.git`. Git lists it as untracked, and libgit2 does not.

### Which tracked files a rule may ignore

NoTrackedIgnoredFiles needs an answer for every tracked file, and asking libgit2 costs the same for each. So the library first compares the paths in the index with the ignore rules by itself (`PossibleIgnoreRules`), and asks libgit2 only about the files that a rule may match. In a healthy repository that is none.

- **Only its no counts.** A yes is a question to libgit2. A wrong no would hide an ignored file, so whatever is not certain is a yes: a rule that ignores may match too much, and a `!` rule counts only when it matches for sure. Property tests compare it with libgit2 on random rules.
- **The same rules as Git.** It goes down the folders of a path, and reads the global ignore file, `.git/info/exclude`, and each `.gitignore`, in the index or not. The last rule that matches decides, and nothing brings a file in an ignored folder back.
- **Letter case.** An ignoring rule matches whatever the case. A `!` rule has to match in the same case, and one with a capital letter in brackets or after a backslash does not count: with `core.ignorecase`, Git matches such a letter with nothing.
- **It goes by the index.** So a file that is deleted from disk, or left out by a sparse checkout, is asked about like any other.

Not covered: a `.gitignore` that a sparse checkout leaves out. Git reads it from the index then, and the library reads the files on disk only.

### One repository for all checks

`RunAll` opens the repository once, and all its checks read that one. What more than one of them needs, the entries of the index, [the walk](#one-walk-over-the-working-tree) and the rules, is read when the first check asks for it and kept until `RunAll` returns. A check that is called by itself opens the repository for itself.

- **Same answers.** So a check can run in two ways, and both must give the same answer. The tests of the checks run each one both ways, on every repository they build, and so do the scripts.
- **Nothing passes from one check to the next** but what was read. A check that adds [ignore rules](#ignore-rules) in memory changes how libgit2 answers from then on, so `RunAll` removes them after each check. Left there, they beat a `.gitignore` that is not in the index yet, and the next check could report a file that Git does not ignore.
- **Threads.** The open repository belongs to one call of `RunAll` and never leaves it, so calls that run in parallel on one `GitAssert` share no handle.

## Test tooling

- Unit tests use LibGit2Sharp to set up scenarios: in-process, fast, and no git processes to clean up. They cut libgit2 off from the machine's and the user's git config, so a scenario gives the same result on every machine.
- Both test projects run every test in parallel, the tests of one class included (xUnit's parallel mode `all`), so the suite itself exercises a `GitAssert` shared between parallel tests. A test that changes process-wide state, such as the current directory, runs alone.
- `ThisRepositoryTests` runs every check, and `RunAll`, on this repository itself. It lives in a test project of its own, `GitAssertions.Architecture.Tests`, which holds rules about this repository and does not cut libgit2 off from git config: libgit2 settings are process-wide, and a real repository has to be read as `git status` reads it, as a user's own test project reads theirs.
- Integration tests (Phase 5 in tasks.md) create the tricky scenarios with the real git CLI, as scripts, so libgit2 is checked against real Git: line endings (`core.autocrlf` and `.gitattributes`), `git add -f`, files committed before an ignore rule, negated ignore rules, and operations left in progress. They also set up the states libgit2 cannot create at all, such as bisect, a cherry-pick or revert of several commits, and a rebase stopped by a failing `--exec`; those scenarios are tested with real Git only, never by writing Git's state files by hand. A stale index.lock will be tested the same way, with the NoStaleIndexLock check *(later)*.
- The CLI tests run git through `GitCli`, the runner the `GitAssertions.Testing` package ships (see [Packaging](#gitassertionstesting)), on CliWrap, with a timeout that kills git's whole process tree, so no process is left running. Git is cut off from the machine's and the user's config, as libgit2 is in the unit tests. The tests are tagged as integration tests and run on CI with the others, on every platform CI runs. A missing git, or one older than 2.32, fails them instead of skipping them, so they cannot drop out unnoticed.
- A script scenario's verified file holds git's own answer about the repository (`git status --porcelain --untracked-files=all` and `git ls-files -i -c --exclude-standard`) above the `RunAll` result, so a disagreement between the library and git shows in one file, and a git version that answers differently fails the test.
- A random test lets git judge the [ignore rules](#ignore-rules): it writes random rule sets, from a fixed seed, into a small repository, and the files NoUntrackedFiles and NoTrackedIgnoredFiles report, by themselves and in `RunAll`, must be those of `git ls-files -o --exclude-standard` and `git ls-files -i -c --exclude-standard`. A plain run takes a few seconds; a longer one is explicit, for a change to how the checks read ignore rules.
- Property tests say what must hold for any input, and [CsCheck](https://github.com/AnthonyLloyd/CsCheck) makes other random input in every run. All of them are explicit and run by hand, so a plain run and CI give the same answer every time. Four of them compare a shortcut with the longer way that needs none: the quick look for name clashes with the thorough one, the [walk](#one-walk-over-the-working-tree) with one that has the dropped `!` rules from the start, the comparison of [paths with rules](#which-tracked-files-a-rule-may-ignore) with asking libgit2 about every file, and a run limited to some folders with that part of a full one. A wrong shortcut would make a check pass by mistake. In the fifth, git judges ignore rules with a typing error, for a minute. A failure prints the smallest input found that fails, and a seed that repeats it (README, Build).
- `RealRepositoriesManualTests` lets git judge the checks on popular public repositories, on the fresh clone and after random changes. It is run by hand and never on CI, because it downloads several GB (README, Build).
- Speed is measured by hand, never on CI, whose shared machines give no steady times. `GitAssertions.Benchmarks` (BenchmarkDotNet) measures `Open`, each check, and `RunAll` on 200 and 10,000 tracked files, warmed up and as the first call of a process, and a call of `GitCli` in the same two ways, and is built with the solution so that it cannot go stale. Other benchmarks measure repositories that are not generated (`microsoft/vscode` and `dotnet/runtime`), and generated ones that are unusual: a folder that a `!` rule brings back, a sparse checkout, and a stale index. Its processes are cut off from the user's git config with environment variables, because doing it through libgit2, as the unit tests do, would load libgit2 before the first call it measures. The Markdown reports of the full runs worth comparing with are committed in its `Results` folder, one folder for each run. `PerformanceManualTests` in `GitAssertions.Tests` runs the checks on 100,000 tracked files and on four other large repositories, and asserts that each check stays within a limit: a test's usual deadline of 30 s, and on the 100,000 files 10 s, with NoTrackedIgnoredFiles at most 6 times as long as NoUnstagedChanges. The same ratio holds NoUntrackedFiles too where 10,000 ignored files lie beside as many tracked ones. A copied repository of 100,000 files, the worst case, has no limit and a category of its own: its test writes the times and asserts that `RunAll` is healthy. All tests of the class are explicit, so a plain run lists them as not run, and they run alone.

### Platforms

- CI builds and runs the tests on Windows, Linux, and macOS (`windows-latest`, `ubuntu-latest`, and `macos-latest`), one job per platform (a matrix, so one platform failing does not cancel the others). Linux and macOS behave differently in ways the checks depend on: the executable bit is a real file mode, symbolic links need no privileges, and no machine-wide `core.autocrlf` is set. Linux paths are case-sensitive, macOS paths are case-insensitive by default, and a macOS temporary folder is reached through a symbolic link (`/var` is `/private/var`), so a path read back from Git can differ from the one the test created. A test that depends on one platform's behavior, such as the file mode test, is written for each platform or skipped on the one where it does not apply, and says so in its header.
- The missing `core.autocrlf` is why a file that is CRLF in the working tree and LF in the index reads as modified on Linux and macOS, while Windows hides it. `ThisRepositoryTests` shows it: it reads this repository as `git status` does. Files here are LF (`.editorconfig`: `end_of_line = lf`).

## Configuration

`RunAll` takes the checks to skip, the paths that must be ignored, and the folders to look in, in `RunAllOptions` (see [Public API](#public-api)). `RunAll()` runs every check, and individual checks take no options.

Later:

- Allow-list of paths or globs to skip per check.
- Expected branch name for OnExpectedBranch.

## Failure messages

Tests assert against these templates, so every v1 message follows them exactly. In the templates, `<...>` is a placeholder; everything else is literal.

### Common format

```text
<Rule>: <summary>
  <entry>
  <entry>
Fix:
  <command>
Or <alternative description>:
  <command>
Or <destructive alternative>, if it is not needed. <What is lost>, so an agent may need a person to confirm it.
```

- **First line:** the rule name, a colon, and a one-sentence summary with the count, e.g. `NoUnstagedChanges: 2 files have unstaged changes.` Use the singular form for one item (`1 file has`).
- **Entries:** one per line, indented two spaces. Paths are relative to the repository root and use `/` separators. Where a check reports a kind of change, the entry is `<kind>: <path>`. Entries are sorted ordinally by their whole line, so the entries of one kind stay together (`deleted: old.txt` comes before `modified: readme.txt`), and commands list the paths in entry order.
- **Limit:** at most 20 entries. When there are more, the 21st line is `  ...and <n> more. Run the check again after fixing these.` `CheckResult.Files` still holds every offending path. Path length and total message size are capped too (see [Output limits](#output-limits)).
- **`Fix:`** one command line, indented two spaces, that fixes exactly the listed entries, in whichever folder of the working tree it is run. NoNameClashes is the exception: it needs a few lines for each entry, and `git mv` works only in the root, so the label says so. Paths are separated from options with `--`.
- **Paths in a command** start with `:/`, which git reads from the root of the repository in every folder ([pathspec](https://git-scm.com/docs/gitglossary#Documentation/gitglossary.txt-pathspec)): `:/src/a.cs`. The entries above the command have no `:/`. A path whose first character is `-`, `_`, `,`, `=`, or `@` starts with `:/:` instead, e.g. `:/:_config.yml`. Git takes such a character after `:/` for more pathspec magic and stops with `fatal: Unimplemented pathspec magic '_'`; the second colon ends the magic. In the templates below, `<paths>` stands for paths written this way.
- **`Or ...:`** zero or more alternatives, each with its own command line, or a plain sentence when there is no single command (e.g. editing .gitignore).
- **A destructive alternative is said in words, never given as a command.** An alternative is destructive when it cannot be undone, because Git never stored what it destroys (deleting untracked files, discarding unstaged changes), or when it throws away the work done so far (aborting a merge). It is always a sentence of the form of the last line of the template above, and always the last of the fixes. It names no command, so nothing can be pasted, and an agent told to make the checks pass is not pointed at a command, or at a broader one such as `git clean -fd`. It warns, and it leaves the decision to a person. NoNameClashes is the exception: its `git restore` is part of the only fix that works on every system, and the label above it says what is lost.
- **Paths per command:** a command takes the paths of the listed entries it is right for, in entry order. A command that is wrong for a kind of entry leaves those out, and a command with no path left is left out with its label line. So in NoTrackedIgnoredFiles `git rm` takes the staged entries, and `git check-ignore` the committed ones.
- **Sentences per entry:** a sentence that holds for only some kinds of entry is printed only when some entry is of such a kind (the discard sentence of NoUnstagedChanges).
- **Quoting:** a path goes into a command only if it is *shell-safe* (see [Shell-safe paths](#shell-safe-paths)). A shell-safe path is wrapped in double quotes when it contains anything other than ASCII letters and digits, `.`, `_`, `-`, and `/`, e.g. `":/docs/my notes.md"` or `":/docs/café.md"`: the quotes go around the `:/` too. The `:/` itself needs none. Inside double quotes, the allowed characters are literal in bash, PowerShell, and cmd.
- **Unsafe paths:** a path that isn't shell-safe is still listed as an entry, in escaped form, but is left out of every command. After the commands, the message adds `Not included in the commands above because the path contains characters that are unsafe in a shell; handle it by hand:` followed by each such path, escaped and indented two spaces. If no listed path is shell-safe, the command lines are omitted and only this note is printed (a sentence-only fix line, which holds no command, stays). The note names only a path that a command with paths would have taken, so a check whose fixes take no paths prints none.
- **Line endings:** `\n` between lines, no trailing newline.
- **Healthy result:** `Message` is `<Rule>: OK.` and `Files` is empty.

### NoUntrackedFiles

```text
NoUntrackedFiles: <n> untracked file(s) found.
  <path>
Fix:
  git add -- <paths>
Or ignore them: add the paths to .gitignore. Do this for any file with a password or a key in it.
Or delete them, if they are not needed. Deleting cannot be undone, so an agent may need a person to confirm it.
```

Example:

```text
NoUntrackedFiles: 2 untracked files found.
  docs/my notes.md
  tmp/notes.txt
Fix:
  git add -- ":/docs/my notes.md" :/tmp/notes.txt
Or ignore them: add the paths to .gitignore. Do this for any file with a password or a key in it.
Or delete them, if they are not needed. Deleting cannot be undone, so an agent may need a person to confirm it.
```

The last sentence is printed whatever the paths are, also when none of them is shell-safe: it names no path.

So is the one about a password or a key. The library does not look for secrets (see [Non-goals](#non-goals)), so it cannot say which file holds one, and `git add` is offered for every file. The sentence tells the reader, who can look into the file, what to do with it.

### NoUnstagedChanges

Entry kinds: `modified`, `deleted`, `new (intent to add)`. There is no `renamed` kind: a file moved without `git mv` is listed as its old path, `deleted`. `new (intent to add)` is a file recorded with `git add -N`, which Git holds with no content: it gets `git add`, and is no reason for the discard sentence, because discarding it would empty the file and leave it unstaged still.

```text
NoUnstagedChanges: <n> file(s) have unstaged changes.
  <kind>: <path>
Fix:
  git add -- <paths>
Or discard the changes, if they are not needed. Discarding cannot be undone, so an agent may need a person to confirm it.
```

`git add` takes every listed path. The `Or discard the changes` sentence is left out when every entry is `new (intent to add)`, and printed when any other kind is among the entries.

Example:

```text
NoUnstagedChanges: 2 files have unstaged changes.
  deleted: old.txt
  modified: readme.txt
Fix:
  git add -- :/old.txt :/readme.txt
Or discard the changes, if they are not needed. Discarding cannot be undone, so an agent may need a person to confirm it.
```

Example with a file recorded with `git add -N`:

```text
NoUnstagedChanges: 2 files have unstaged changes.
  modified: readme.txt
  new (intent to add): notes.txt
Fix:
  git add -- :/readme.txt :/notes.txt
Or discard the changes, if they are not needed. Discarding cannot be undone, so an agent may need a person to confirm it.
```

Example with only that file:

```text
NoUnstagedChanges: 1 file has unstaged changes.
  new (intent to add): notes.txt
Fix:
  git add -- :/notes.txt
```

### NoConflicts

```text
NoConflicts: <n> file(s) have unresolved conflicts.
  conflicted: <path>
Fix: resolve the conflicts in each file, then run:
  git add -- <paths>
```

Example:

```text
NoConflicts: 1 file has unresolved conflicts.
  conflicted: src/Program.cs
Fix: resolve the conflicts in each file, then run:
  git add -- :/src/Program.cs
```

### NoOperationInProgress

No entries; `Files` is empty even on failure. `<operation>` is `merge`, `rebase`, `cherry-pick`, or `revert` (all libgit2 rebase variants map to `rebase`, and a cherry-pick or revert of several commits, `CherryPickSequence` and `RevertSequence`, maps to `cherry-pick` and `revert` like one of a single commit). A bisect (`Bisect`) has no `--continue` and no `--abort`: it ends with `git bisect reset`, so it has a template of its own, below.

```text
NoOperationInProgress: a <operation> is in progress.
Fix: once any conflicts are resolved and staged, run:
  git -c core.editor=true <operation> --continue
Or abort it, if it is not wanted. Aborting throws away the conflict resolutions made so far, so an agent may need a person to confirm it.
```

Example:

```text
NoOperationInProgress: a merge is in progress.
Fix: once any conflicts are resolved and staged, run:
  git -c core.editor=true merge --continue
Or abort it, if it is not wanted. Aborting throws away the conflict resolutions made so far, so an agent may need a person to confirm it.
```

Aborting is a destructive alternative (see [Common format](#common-format)). It makes the check pass at once, so as a command it would be the quickest one to paste, and the conflicts resolved so far would be gone. `git bisect reset` below loses nothing, so it stays a command.

`-c core.editor=true` names `true` as the editor, a program that does nothing and ends at once, so git keeps the commit message it has prepared. Without it git opens an editor for the message, and an agent, which has no terminal to close it in, waits there until its timeout. A cherry-pick and a revert open an editor only when git runs in a terminal; they get the same command, because some agents run git in one. Git for Windows brings `true` with it, so the command works from Git Bash, cmd, and PowerShell. It has two limits, both accepted:

- The editor stays off for every step that this command goes through. When an interactive rebase still has a `reword` or `squash` step to come, that step keeps the prepared message too, and git says nothing about it. A person who wants to write a message leaves `-c core.editor=true` out.
- An editor named in the environment variable `GIT_EDITOR` still opens, because git [asks that variable first](https://git-scm.com/docs/git-var#Documentation/git-var.txt-GITEDITOR).

An operation can also stop with no conflict: `git merge --no-commit` stops before the merge commit, and an interactive rebase stops at an `edit` step or after an `--exec` command fails. The check cannot tell the two cases apart, because the state does not: a merge is `Merge` with a conflict or without one, and a rebase stopped on a conflict is `RebaseInteractive`, the same as one stopped without. So every operation has one wording, "once any conflicts are resolved and staged", which is true in both cases, and the command after it fits both. When there are conflicts, NoConflicts' own block in the `RunAll` message already says to resolve them and to run `git add`.

A bisect, `git bisect start` and every step after it until `git bisect reset`, is named as a bisect. It checks out a commit of its own and keeps its state in the repository until `git bisect reset` ends it and returns to the branch or commit where it started, so that command is the only fix; the message names no file. It is not an operation that stopped on a conflict, so the Fix line does not mention conflicts.

```text
NoOperationInProgress: a bisect is in progress.
Fix: to end it and return to where you started, run:
  git bisect reset
```

Any other operation libgit2 reports uses `a Git operation (<name>) is in progress.` with the fix line `Fix: run "git status" to see how to finish or abort it.` and no command. `<name>` is libgit2's name for it, the `CurrentOperation` value. Only `git am` (`ApplyMailbox`, `ApplyMailboxOrRebase`) is left to it; a later task gives `git am` its own name and Fix lines. It is not tested.

```text
NoOperationInProgress: a Git operation (<name>) is in progress.
Fix: run "git status" to see how to finish or abort it.
```

Example:

```text
NoOperationInProgress: a Git operation (ApplyMailbox) is in progress.
Fix: run "git status" to see how to finish or abort it.
```

### NoTrackedIgnoredFiles

When a folder is itself ignored and every tracked file under it is ignored, the folder is one entry, `<folder>/ (<k> files)` (`(1 file)` for one), and the commands take the folder. The entry is the topmost such folder, so `src/App/bin/` stands for everything under it. A folder that holds a tracked file the check does not report is never grouped, so the command never untracks a file the message did not list. Other files are listed one by one. `<n>` counts entries, a folder as one; `Files` holds every individual file.

```text
NoTrackedIgnoredFiles: <n> tracked path(s) match ignore rules.
  <path>
  <folder>/ (<k> files)
Fix (the files stay on disk), then commit:
  git rm -r --cached -- <staged paths and folders>
See which rule matches:
  git check-ignore -v --no-index -- <committed paths and folders>
If it belongs in the repository, keep it: add !/<path> to .gitignore, below that rule.
Or stop tracking it with git rm --cached, then commit. The next pull deletes it from everyone else's disk, so an agent may need a person to confirm it.
```

An entry is **committed** when HEAD holds the file, or at least one of the files that a folder stands for. Otherwise it is **staged**. The `Fix` block is for the staged entries, and everything after it for the committed ones; a part with no entry is left out.

- `git check-ignore` only reads, so pasting it blindly is safe. It answers with the file, the line and the rule: `.gitignore:1:[Dd]ebug/`. It gets a folder with its last slash. Without it, git would not know that a folder gone from disk was one, and would name no rule for it, because a rule such as `bin/` matches only a folder.
- With several committed entries, the last two lines are:

  ```text
  If any of them belongs in the repository, keep it: add a ! rule for it to .gitignore, such as !/<path>, below the rule that matches it.
  Or stop tracking them with git rm --cached, then commit. The next pull deletes them from everyone else's disk, so an agent may need a person to confirm it.
  ```

  `<path>` is the first of them that is shell-safe, in ordinal order.
- Only a [shell-safe](#shell-safe-paths) path is written as a rule, because such a path holds no character that means something else in a `.gitignore`. When there is none, the rule is left out: `add a ! rule for it to .gitignore, below the rule that matches it.`

Not covered, both rare:

- When the rule is in a deeper `.gitignore`, such as `tools/.gitignore`, a `!` rule in the root one does not win. It has to go into the deeper file, with the path written from there: `!/bin/`, not `!/tools/bin/`.
- "Committed" means in HEAD. A file that a merge in progress brings in from the other branch counts as staged, and so does a committed file renamed to an ignored path.

Example:

```text
NoTrackedIgnoredFiles: 2 tracked paths match ignore rules.
  bin/ (12 files)
  secrets.json
See which rule matches:
  git check-ignore -v --no-index -- :/bin/ :/secrets.json
If any of them belongs in the repository, keep it: add a ! rule for it to .gitignore, such as !/bin/, below the rule that matches it.
Or stop tracking them with git rm --cached, then commit. The next pull deletes them from everyone else's disk, so an agent may need a person to confirm it.
```

Example with a staged file and a committed folder:

```text
NoTrackedIgnoredFiles: 2 tracked paths match ignore rules.
  .env
  src/Debug/ (1 file)
Fix (the files stay on disk), then commit:
  git rm -r --cached -- :/.env
See which rule matches:
  git check-ignore -v --no-index -- :/src/Debug/
If it belongs in the repository, keep it: add !/src/Debug/ to .gitignore, below that rule.
Or stop tracking it with git rm --cached, then commit. The next pull deletes it from everyone else's disk, so an agent may need a person to confirm it.
```

### MustBeIgnored

```text
MustBeIgnored: <n> path(s) are not ignored.
  <path>
Fix: ignore them again in .gitignore. Either a rule is missing there, or a ! rule brings them back.
Do not add their files to Git, even if another message offers git add.
```

The paths are those of the option, as written there. The last sentence is there because NoUntrackedFiles fails too when the files are on disk, and offers `git add` for them. No line suggests taking a path out of the option.

Example, in the message of `RunAll`:

```text
2 of 7 Git checks failed.

MustBeIgnored: 1 path is not ignored.
  secrets/
Fix: ignore them again in .gitignore. Either a rule is missing there, or a ! rule brings them back.
Do not add their files to Git, even if another message offers git add.

NoUntrackedFiles: 1 untracked file found.
  secrets/key.txt
Fix:
  git add -- :/secrets/key.txt
Or ignore them: add the paths to .gitignore. Do this for any file with a password or a key in it.
Or delete them, if they are not needed. Deleting cannot be undone, so an agent may need a person to confirm it.
```

### NoNameClashes

An entry is all spellings of one name, joined by ` and `, a folder with a slash at the end. `<n>` counts entries. Each kind of entry has a block of its own, which is left out when there is no such entry. The two rename blocks repeat their commands for every listed entry of their kind.

```text
NoNameClashes: <n> name(s) is/are tracked in more than one letter case.
  <spelling> and <spelling>
Windows, and macOS by default, take such names for one.
<the blocks of the example below>
```

Example, with an entry of each kind:

```text
NoNameClashes: 3 names are tracked in more than one letter case.
  Docs and docs/
  Notes.txt and notes.txt
  Src/ and src/
Windows, and macOS by default, take such names for one.
Fix for two files: rename one of them, in the root of the repository. This throws away unstaged edits to both, so an agent may need a person to confirm it:
  git mv -- Notes.txt <new name>
  git restore -- notes.txt <new name>
Fix for a file and a folder: rename the folder, in the root of the repository. This throws away unstaged edits to both, so an agent may need a person to confirm it:
  git restore -- docs
  git mv -- docs <new name>
  git restore -- Docs <new name>
Fix for two spellings of a folder: move the files of one to the other, one by one. Create a missing subfolder first. Never move a file to a name that is taken there, in any letter case: on Windows, Git replaces that file without a warning. Give it a new name instead.
For example, in the root of the repository:
  git mv -- Src/b.txt src/
```

- `<new name>` is printed as it is, because only the reader can choose the name. It is always the last word of a command, and bash, PowerShell and cmd refuse such a line when it is pasted unchanged. With a word after it, the `>` could overwrite that file.
- The paths have no `:/` in front, because `git mv` refuses it. So the commands are for the root of the repository.
- **Two files.** On Windows, `git mv` takes along the one file on the disk, which may hold the text of the other. `git restore` writes both again from the index. With three spellings the commands are for the first two, and the next run is about the rest.
- **A file and a folder.** The first `git restore` puts the folder on the disk, in case Windows has the file there: `git mv` fails without it. The folder is renamed and not the file, because restoring the file over the folder could delete untracked files in it.
- **Two spellings of a folder.** The files go one by one, because `git mv -- Src/sub src/` fails on Windows. The example moves a file to the spelling that holds the most files, or to the last one in ordinal order when they hold the same number. It takes the first file whose name is not taken there, and whose subfolder is there already, because `git mv` creates none. When no file is like that, the two lines of the example are left out. On Windows, `git mv -- Src/a.txt src/` would replace a tracked `src/a.txt` and print nothing.
- A known gap, accepted: on Windows, Git refuses to move a file between two spellings of a folder that differ in a letter outside A to Z, such as `É/` and `é/` (`destination exists`). It changes nothing then, and the command works on Linux.

### RunAll message

When every check is healthy, `Message` is `All Git checks passed.`

Otherwise it is a header line followed by the `Message` of each failing check, in `Results` order, separated by a blank line. `<n>` is the number of checks that ran, 6 when none is skipped, and one more with `MustBeIgnored`:

```text
<f> of <n> Git checks failed.

<failing check message>

<failing check message>
```

Example:

```text
2 of 6 Git checks failed.

NoUntrackedFiles: 1 untracked file found.
  tmp/notes.txt
Fix:
  git add -- :/tmp/notes.txt
Or ignore them: add the paths to .gitignore. Do this for any file with a password or a key in it.
Or delete them, if they are not needed. Deleting cannot be undone, so an agent may need a person to confirm it.

NoUnstagedChanges: 1 file has unstaged changes.
  modified: readme.txt
Fix:
  git add -- :/readme.txt
Or discard the changes, if they are not needed. Discarding cannot be undone, so an agent may need a person to confirm it.
```

When checks are skipped, the line after the first one names them, in the fixed order of the checks, whether or not a check failed:

```text
All Git checks passed.
Skipped: NoConflicts, NoOperationInProgress.
```

```text
1 of 5 Git checks failed.
Skipped: NoUnstagedChanges.

NoUntrackedFiles: 1 untracked file found.
  tmp/notes.txt
Fix:
  git add -- :/tmp/notes.txt
Or ignore them: add the paths to .gitignore. Do this for any file with a password or a key in it.
Or delete them, if they are not needed. Deleting cannot be undone, so an agent may need a person to confirm it.
```

When every check is skipped, the first line is `No Git checks ran.`

When the option `Folders` limits the run, the next line names the folders, in the order of the option, and the checks that looked only there. A skipped check is not among them, and when none is left the line is not printed:

```text
2 of 6 Git checks failed.
Only in src/Billing/ and directly in the folders above: NoUntrackedFiles, NoUnstagedChanges, NoTrackedIgnoredFiles.

NoUntrackedFiles: 2 untracked files found.
  src/Billing/New.cs
  todo.txt
Fix:
  git add -- :/src/Billing/New.cs :/todo.txt
Or ignore them: add the paths to .gitignore. Do this for any file with a password or a key in it.
Or delete them, if they are not needed. Deleting cannot be undone, so an agent may need a person to confirm it.

NoUnstagedChanges: 2 files have unstaged changes.
  modified: src/Billing/Invoice.cs
  modified: src/Directory.Build.props
Fix:
  git add -- :/src/Billing/Invoice.cs :/src/Directory.Build.props
Or discard the changes, if they are not needed. Discarding cannot be undone, so an agent may need a person to confirm it.
```

No message suggests skipping a check: an agent told to make the tests pass would do that first, instead of fixing the repository. The README explains the option.

Later checks will follow the same common format when they are added.

## Security

The library is read-only and runs in-process, so its attack surface is small. These rules cover what remains.

### Shell-safe paths

A person or an agent may paste a `Fix:` command straight into a shell. File names can come from outside the repository's commits, such as a download, an unpacked archive, or generated output, so a name such as `$(rm -rf ~).txt`, or one that contains a newline, must never be able to inject a command. Even ordinary names hold spaces and non-ASCII letters, which a command must quote right.

- A path is **shell-safe** when every character is a Unicode letter or digit, a space, or one of `. _ - / + , = @`. Anything else makes the path unsafe, including `:`, `$`, backtick, `"`, `'`, `%`, `!`, `^`, `&`, `|`, `;`, `<`, `>`, `(`, `)`, `*`, `?`, `[`, `]`, `{`, `}`, `#`, `~`, and every control or format character (Unicode categories Cc and Cf, which include newline, tab, ESC, and bidirectional overrides).
- Only shell-safe paths appear in commands (see [Common format](#common-format)). Unsafe paths are never quoted or escaped into a command, because no single escaping is correct for bash, PowerShell, and cmd at once.
- **Escaped display:** wherever a path is printed outside a command (entries and the unsafe-path note), control and format characters are replaced with escapes: `\n`, `\r`, `\t`, and `\u{XXXX}` for the rest (hex code point). A literal backslash is printed as `\\`. This keeps one path on one line and stops terminal escape sequences from reaching logs.
- The rest of each message is fixed text from the templates, so paths are the only untrusted input. A sentence that names a path, as in [NoTrackedIgnoredFiles](#notrackedignoredfiles), names only a shell-safe one.

Example with one safe and one unsafe untracked file (the second name contains `$(...)` and a newline):

```text
NoUntrackedFiles: 2 untracked files found.
  $(rm -rf ~)\n.txt
  tmp/notes.txt
Fix:
  git add -- :/tmp/notes.txt
Or ignore them: add the paths to .gitignore. Do this for any file with a password or a key in it.
Or delete them, if they are not needed. Deleting cannot be undone, so an agent may need a person to confirm it.
Not included in the commands above because the path contains characters that are unsafe in a shell; handle it by hand:
  $(rm -rf ~)\n.txt
```

### Output limits

- At most 20 entries per check (see [Common format](#common-format)).
- A path longer than 200 characters is shortened, in entries and in the unsafe-path note, to its first 100 and last 60 characters joined by `...`, and it is treated as unsafe, so it never appears in a command. The shortening comes first and the escaping after it, so a cut never splits an escape; a cut that would split a surrogate pair (a character such as an emoji, two UTF-16 units) drops the left-over half.
- A single check's `Message` is at most 16,000 characters. If a message would exceed that (which the other limits should prevent), it is cut at the last full line that fits and ends with `  ...message truncated.` A `RunAll` message is therefore at most seven check messages plus its header, the line that names the skipped checks, and the line that names the folders.
- `CheckResult.Files` is not truncated; it holds the raw paths for programmatic use.

### Untrusted repositories and libgit2

- The library never executes anything a repository asks for: no hooks, no filter drivers (clean/smudge/process commands from `.gitattributes` and config), no fsmonitor, and no other external commands. LibGit2Sharp does not run hooks or external filter drivers, and the library registers no filters of its own.
- The library does not change libgit2's global settings. In particular, it leaves repository owner validation (`safe.directory`) switched on.
- libgit2's settings belong to the whole process, so the two rules above hold only while the calling process leaves them alone: a filter its own code registered through LibGit2Sharp (`GlobalSettings.RegisterFilter`) runs during the checks, as during any libgit2 read, and owner validation it switched off stays off. The library says so in the README and refuses nothing for it: a check runs as usual while owner validation is off, because a caller that switched it off chose to.
- Trust model: the library trusts the repository it checks as much as building it does, and adds no defense of its own against a hostile one. The checks are meant to run in the test suite of the repository they check, so that repository is built first, and the build runs its code with the user's rights; and git reads the repository's config before the library does, whenever an IDE or a shell prompt runs `git status`.
- File names stay untrusted input: they can come from outside the repository's commits, such as an untracked download, an unpacked archive, or generated output, and fix lines are run in a shell (see [Shell-safe paths](#shell-safe-paths) and [Output limits](#output-limits)).

### Information in messages

Messages usually end up in test output and CI logs, so they reveal file names, which may include sensitive ones such as `.env` or `secrets.json`. They never include file contents. This is accepted by design; callers who publish CI logs should keep that in mind.

### Test cleanup

`TempRepo` keeps its repository in a `TemporaryDirectory` (Meziantou.Framework.TemporaryDirectory), a uniquely named folder under the system temp directory that is deleted on dispose. Its delete clears read-only flags (libgit2 writes read-only files under `.git/objects`), retries a locked file, and removes a junction or symlink as a link without following it, so nothing outside the folder is touched. `TempRepo` releases the repository handle before the folder is deleted.

### Supply chain

- Every GitHub Action is pinned to a full commit SHA, with its exact release in a comment: `uses: actions/checkout@<40 hex digits> # v7.0.1`. A tag can be moved by whoever controls the action's repository, and every run then executes the commit it points to; a commit SHA cannot be moved. A SHA is taken from the action's own repository, never from a fork. `WorkflowPinTests` (in `GitAssertions.Architecture.Tests`) fails on any `uses:` line of a workflow or a composite action that is not pinned this way, a local `./` action, or a Docker image pinned by digest, so a tag added later is found before it is committed.
- Dependabot keeps NuGet packages and GitHub Actions up to date (`.github/dependabot.yml`), with Dependabot alerts and security updates switched on. It is the whole policy for libgit2 as well: libgit2's own advisories are filed against the C library, not against the NuGet package, so neither Dependabot nor NuGetAudit flags them, and a libgit2 fix arrives when LibGit2Sharp ships a release with it, as an ordinary update. There is no separate watch of libgit2 advisories: this is a small tool, and it gets no more upkeep than it critically needs. The file has one entry for each ecosystem, both at the repository root and weekly, with the analyzer packages in one group, and it ignores `Verify.XunitV3`, which `Directory.Packages.props` pins to its last free version.
- Package versions are central (`Directory.Packages.props`), exact, and never floating. There are no NuGet lock files. A library's lock file does not reach the projects that use it. NuGet resolves the lowest applicable version, so exact versions already make a restore repeatable, and a version missing from the feed makes NuGet take a higher one with warning NU1603, which `TreatWarningsAsErrors` turns into an error. Lock files would also differ by configuration, because the analyzer packages are referenced under `Debug_Analyzers` and `Release_Analyzers` only, and a locked restore breaks when the SDK rolls forward (`global.json`, `latestFeature`).
- CI workflows run with read-only token permissions (`permissions: contents: read`). In place already: keep it in every new workflow. The one exception is the CodeQL job, which gets `security-events: write`, at job level only, to upload its results.
- CodeQL code scanning runs on every push to `main`, every pull request, and weekly (`.github/workflows/codeql.yml`); it is free because the repository is public. It analyzes the C# code, compiled by a plain `Debug` build, and the workflows themselves, with the `security-extended` queries. Its findings are alerts in the repository's Security tab and do not fail the run: the gate is the `Release_Analyzers` build in `ci.yml`.
- Publishing to NuGet *(later)*: the package has SourceLink and no author signature. A code-signing certificate costs money every year, and most packages on nuget.org have none; nuget.org signs every package with its own repository signature, so what vouches for a version is who can push it. The publish job uses nuget.org Trusted Publishing: it exchanges GitHub's OIDC token (`permissions: id-token: write`) for a short-lived API key through the `NuGet/login` action, so no long-lived key is stored in the repository's secrets. Only that job gets `id-token: write`, and every action in its workflow is SHA-pinned.

## Implementation notes and catches

- Always dispose `Repository` (wrap it in `using`). Leaked handles can lock files in .git on Windows. `GitAssert` opens one per call, of a check or of `RunAll`, and disposes it before returning; it never keeps one in a field, because a shared handle disposed on one thread while another reads it is a native access violation that ends the test run.
- Make sure the right native libgit2 binary is copied to the output on every build agent and platform.
- Status can differ a little from `git status` because of autocrlf / line endings, file mode, and some gitignore edge cases; the script scenarios check the known ones against real Git (see [Test tooling](#test-tooling)). Turn on `RecurseUntrackedDirs` when listing untracked files. `IncludeIgnored` is on only for the first pass of the [walk](#one-walk-over-the-working-tree), which asks again about some of what it ignored.
- LibGit2Sharp is maintained but releases slowly, so a libgit2 fix can take weeks to reach this library. It arrives through Dependabot (see [Supply chain](#supply-chain)).
- Where libgit2 answers differently from Git, the library makes up for it, and `WorkaroundTests` pins the wrong answer of libgit2 alone. So the update that brings a fix fails a test there. That is good news: the comment in `src` that names the test says which code can go.
