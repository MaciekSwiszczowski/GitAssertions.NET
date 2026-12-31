# GitAssertions.NET — TDD Task List

What is left to build, and what was built and why. What the library does is in [specification.md](specification.md).

Phases 0 to 8 are done. What is left, in this order: [Phase 9](#phase-9-before-10), [Phase 11](#phase-11-performance), [Phase 12](#phase-12-options-and-file-names), and after 1.0 [Phase 13](#phase-13-nice-to-have), whose tasks are picked up when they are needed. The next release, 0.4, takes some tasks of Phase 12 early: T9.41 has the list. There is no Phase 10.

| Release | Closes | Contents |
|---|---|---|
| 0.1 | Phase 4 | The five checks and RunAll, with every test run in parallel. |
| 0.2 | Phase 6 | Integration tests with real Git, and accurate messages. |
| 0.3 | Phase 8 | Security (Phase 7), and a test package for private testing, kept in a local folder feed. |
| 0.4 | T9.41 | A second test package: the faster checks, the options of `RunAll`, and the first new checks. |
| 1.0 | Phases 9, 11 and 12 | The first release on nuget.org, while the library matures. |

## How a task is written

A task is read by someone who has not read the code: the owner, who picks the next one, an agent that gets it cold, and whoever finds its ID in a commit message.

- It opens with one plain sentence: what gets better for whoever uses the library, or what the tests will be able to catch.
- It answers three questions, in a sentence or two each, with an example where that says more than words:
  - What is this thing, and where does a user of the library, or a developer of it, meet it?
  - Who does what: the library, the test, git, or the person or agent who reads the message?
  - What does a word mean that is only used here? The table [Words used below](#words-used-below) can explain it for every task.
- **What is wrong** shows what happens today, with an example. **What changes** is the solution. **Proof** is the test or the check that shows it works.
- The reason for a choice stays, because without it someone makes the choice again. Its history goes: no dates, no former IDs, no word on who decided it. `git log` has all that. A measurement names the version of the tool, not the day.
- One task is one small change, with a commit of its own (INVEST: Independent, Negotiable, Valuable, Estimable, Small, Testable). The generic behavior comes first. Each corner case, such as one more operation named in a message, is a later task.
- A feature goes red, green, refactor: failing tests from the spec first, then the simplest code that passes, then cleanup.
- A done task is ticked and stays, because commits name it. It says what was wrong, what changed and why, in the same plain words. It keeps its measurements and the gaps that were accepted, and names the later task that changed its result.
- An ID is never used twice, because commits name it. A task that moves to another phase gets the next free number there, unless a commit names the one it has. These are used up and have no task below: T2.5, T3.3, T3.7, T7.3 to T7.6, T7.8, T7.9, T7.13, T8.3 to T8.14, T9.1 to T9.7, T9.10 to T9.12, T9.15, T9.17, T9.27 to T9.29, T9.31, T10.1 to T10.20, T11.7, T12.4, T13.19.

## Where a security finding goes

- It can happen to a user and is needed before 1.0: Phase 9.
- It can happen, but is not urgent: Phase 13.
- It is critical, which means that it harms a user of the library, such as lost work or a leaked secret: the current phase or Phase 9, as the owner decides.
- It needs a hostile repository, one whose commits or `.git` folder were written to attack the library: out of scope. The library trusts the repository it checks as much as building it does (spec, Security).
- It needs a file name made up to attack the library: no new defense is added. File names can come from outside the commits, so a command takes only shell-safe names, and a path prints escaped and shortened. A gap in that is fixed.

## Words used below

A user calls the library in a unit test of their own repository. When a check finds a problem, the test fails and shows a message like this one:

```text
NoUntrackedFiles: 1 untracked file found.
  src/a.cs
Fix:
  git add -- :/src/a.cs
Or ignore them: add the paths to .gitignore. Do this for any file with a password or a key in it.
Or delete them, if they are not needed. Deleting cannot be undone, so an agent may need a person to confirm it.
```

Neither the library nor the test runs the command. The person or the agent who reads the message may paste it into a terminal. The `:/` came with T9.39, so the examples in tasks done before it have none.

| Word | What it means |
|---|---|
| Check | One question about the repository, such as NoUntrackedFiles. A test calls one check, or all of them with `RunAll`. |
| Healthy, passes, fails | A check that finds nothing wrong passes, and its result is healthy. A check that fails throws nothing: it returns a `CheckResult` with `IsHealthy` set to false, and the test asserts on that. |
| Message | The text of a result, `CheckResult.Message`. The one above is an example. |
| Entry | A line of the message that names one file or folder, such as `src/a.cs` above. |
| Agent | An AI program that edits a repository for a person. The library is there to catch what it leaves unfinished. |
| Index | Git's list of the files it tracks, kept in `.git/index`. `git add` puts a file's content there, and the next commit is made from it. |
| Stale index | The index also remembers the size and time of each file. After a repository is copied, or opened from WSL, these no longer match the disk, so every file has to be read again to see whether it changed. |
| Walk | Going through every folder of the repository on disk, as `git status` does. |
| Worktree | A second working folder of the same repository, made with `git worktree add`. |
| libgit2 | The C library that reads the repository for us, through LibGit2Sharp. It is not Git, and sometimes gives another answer. |
| Real Git | The `git` program. Only the tests run it. |
| The Fix, an offered command | The command that the message of a failing check offers, such as `git add -- :/src/a.cs` above. |
| `!` rule | A line in `.gitignore` that starts with `!` and takes something back from an earlier rule: after `*.log`, the rule `!keep.log` makes Git see that one file again. |
| The spec | [specification.md](specification.md), which says what the library does and how each message reads. |
| Spec first | The new message goes into the spec, as a template and an example, before the code changes. |
| Snapshot test | A test that compares the whole result with a `.verified.txt` file, the verified file. A person writes or reviews that file. |
| Script scenario | A snapshot test without code: one file with git commands that build a repository, and one with the expected result. |
| Value test | A test that checks single values with Shouldly. |
| Explicit test | A slow test, marked `Explicit` in xUnit. It runs only when someone asks for it, with `--explicit only`. CI and a plain `dotnet test` leave it out. |
| Mutant | A small change that the tool Stryker.NET makes in the code, to see whether a test notices it. |

## Definition of done

**Behavior tasks** (Phases 1 to 6, and any later task that adds or changes library or test-helper behavior):

- Tests written first and seen failing.
- All tests green locally, on Windows and on Ubuntu (WSL), and on GitHub Actions.
- No leaked Repository handles (temp folders delete cleanly).
- Failure message matches the spec's template for that check, including the copy-pasteable `Fix:` command (checks and RunAll only).

**Infrastructure tasks** (Phase 0, and tasks such as the supply chain, packaging, and branch protection) have no unit tests. Each one is done when its stated proof is shown, for example the command output, the pushed commit, or the green CI run, and nothing that was green before is now red.

## Phase 0: Repository and build

- [x] **T0.1 Create and seed the GitHub repo.** The project has a home on GitHub, with the documents that say what to build. The repository `GitAssertions.NET` got a README, a license, a `.gitignore` for .NET, an `.editorconfig`, the specification and this task list. Proof: the files are on GitHub, and the local clone has the repository as its `origin`.
- [x] **T0.2 Solution skeleton.** An empty solution that builds and runs its tests, so the first feature starts from something that works. It has the class library `GitAssertions` and the xUnit project `GitAssertions.Tests`. `Directory.Build.props` turns on nullable reference types and makes every warning an error. Proof: `dotnet build` and `dotnet test` pass with one placeholder test.
- [x] **T0.3 GitHub Actions CI.** GitHub builds and tests every push to `main` and every pull request, so a change that breaks something is seen there. It ran on Windows only; T8.1 added Linux and macOS. Proof: a pull request shows a green check.

## Phase 1: Test infrastructure

- [x] **T1.1 TempRepo fixture.** Every test gets a Git repository of its own, in a temporary folder that is gone when the test ends. `TempRepo.Create()` makes the folder, initializes the repository, and commits `readme.txt` on the branch `main`; `Dispose` closes the repository and deletes the folder. Proof: `TempRepoTests` shows that the folder is there during the test and gone after it.
- [x] **T1.2 Scenario helpers.** A test says in one readable line what happened to its repository: `repo.AddFile("a.txt").Stage("a.txt").Commit()`. The helpers are AddFile, Stage, Commit, Delete, CreateBranch, Checkout and AddGitIgnore. The ones for a merge, a rebase, a cherry-pick and a revert came with the checks that need them (T3.4, T3.5). Proof: `TempRepoScenarioTests` reads the status of the repository after each helper.

## Phase 2: Core API

- [x] **T2.1 GitAssert.Open.** A test opens a repository once, by its path, and may share that object with tests that run at the same time.
  - **What was wrong.** The first version kept the repository open inside the object. When parallel tests shared one, and one of them disposed it while another was reading, the whole test run crashed with a native access violation.
  - **What changed.** `GitAssert` keeps only the path. Every check opens the repository, reads it, and closes it before it returns, so there is nothing to dispose.
    - `Open` refuses a path that is not the root of a repository, and a bare repository, which has no working files to check.
    - An exception of LibGit2Sharp becomes an `InvalidOperationException` with the same message, so a project that uses the library needs no types of that package.
  - **Proof.** `GitAssertLifetimeTests`: parallel readers share one object, and a wrong path gives an error that says what is wrong with it.
- [x] **T2.2 CheckResult.** Every check answers in the same form: the name of the rule, healthy or not, the files, and a message that says how to fix it.
  - **What changed.** What all messages share is built in one place:
    - The line with the rule comes first, and the entries are sorted the same way on every machine.
    - At most 20 entries are listed, and the rest are counted. `Files` still holds every path.
    - A command has `--` before the paths, so Git never takes a path for an option. A path with a space or a letter such as `ł` is in double quotes.
    - A healthy result reads `NoUntrackedFiles: OK.`
  - **Proof.** `CheckResultTests`, on results written by hand, without a repository. What only some checks print is tested with those checks.

## Phase 3: Version 1 checks

The five checks of version 1, one task each. Every scenario is a snapshot test. Its expected file was written by hand from the spec before the check existed, so it says what the check should print, not what it happened to print. Each check also runs on this repository itself (`ThisRepositoryTests`).

- [x] **T3.1 NoUntrackedFiles.** A test fails when a file was created and neither added to Git nor ignored, such as `tmp/notes.txt` that an agent forgot. Files in a new folder are listed one by one, as `git status --untracked-files=all` does, so the message names the files and not just the folder. Ignored files and empty folders pass. Proof: `NoUntrackedFilesTests`.
- [x] **T3.2 NoUnstagedChanges.** A test fails when a tracked file was edited or deleted, and the change was not staged. That includes a file that was staged and then changed again: a commit would leave the last change out. Line endings and the executable bit count only when `git status` counts them, so with `core.autocrlf=true` a CRLF file that was saved unchanged passes. Proof: `NoUnstagedChangesTests`.
- [x] **T3.4 NoConflicts.** A test fails while a merge conflict is not resolved. The check asks Git's index and does not search the files for `<<<<<<<`, so it finds every kind of conflict: both sides edited a file, both added it, one side deleted it, and a binary file, which gets no markers. A file that was staged with the markers still in it passes, because Git counts it as resolved (T9.24). Proof: `NoConflictsTests`.
- [x] **T3.5 NoOperationInProgress.** A test fails when a merge, a rebase, a cherry-pick or a revert stopped halfway, and nobody finished or aborted it. The message names the operation and its commands. Any other operation gets a general message with libgit2's name for it. T6.1 and T6.2 gave more of them a message of their own, and `git am` is T13.6. T9.9 and T9.25 changed the commands. Proof: `NoOperationInProgressTests`.
- [x] **T3.6 NoTrackedIgnoredFiles.** A test fails when Git tracks a file that an ignore rule matches. An ignore rule does not make Git forget a file: one that was committed before the rule was written, or added with `git add -f`, stays tracked, and shows up in every diff.
  - A build folder is one entry, such as `bin/ (12 files)`. That is only so when the folder itself is ignored and every tracked file in it is reported. Otherwise the offered command would also untrack files that should stay.
  - A file that a `!` rule brings back passes.
  - Proof: `NoTrackedIgnoredFilesTests`.

## Phase 4: RunAll

- [x] **T4.1 RunAll.** One call runs the five checks and reports everything that is wrong at once.
  - **What changed.** `RunAll` runs the checks one after another, in the order of the spec. Its result holds all five results, the failures, and one message: a header, and then the message of each failing check, unchanged.
    - Every check runs as if it were called alone, so each opens the repository for itself. A shared one would save four opens, but it would be a second way to run a check, and it is not safe across threads. T11.5 changed that later, when a whole walk over the disk could be saved too.
    - When a check throws, `RunAll` throws the same exception and stops. A repository that one check cannot read usually fails the others too, and on a large or broken one each could first take its time to fail.
  - **Proof.** `RunAllTests` has two snapshot tests: a clean repository, and the example of the spec, where two checks fail and the three after them still run. A snapshot of `RunAll` has one line for each result, with its files below it:

    ```text
    IsHealthy: False
    Results (5):
      NoUntrackedFiles: IsHealthy False, Files (1):
        tmp/notes.txt
      NoUnstagedChanges: IsHealthy False, Files (1):
        readme.txt
      NoConflicts: IsHealthy True, Files (0):
      NoOperationInProgress: IsHealthy True, Files (0):
      NoTrackedIgnoredFiles: IsHealthy True, Files (0):
    Failures (2):
      NoUntrackedFiles
      NoUnstagedChanges
    Message:
    2 of 5 Git checks failed.
    ...
    ```

    The message of each single result is left out, because the tests of the check pin it, and the last part repeats the failing ones.
- [x] **T4.2 Run every test in parallel.** All tests run at the same time, also those of one class. So the suite itself shows that a `GitAssert` can be shared, and it finds state that tests share by accident.
  - **What changed.** Both test projects set xUnit's [parallel mode](https://xunit.net/docs/running-tests-in-parallel) to `All` (`AssemblyParallelization.cs`). Two groups of tests still run alone: those that change the current directory, which belongs to the whole process, and those that measure time (T11.2).
  - **Proof.** The whole suite is green several times in a row, locally and on CI. A test that fails only in parallel is a finding: the test or the library is fixed, and the test is not taken out of the parallel run without a stated reason.

## Phase 5: Integration tests with real Git

Real Git sets up the scenarios that libgit2 cannot create, and shows whether libgit2 reads a repository as Git does. Only the tests run git; the library never does (spec, Goals). These tests are tagged as integration tests, and CI runs them with all the others.

- [x] **T5.1 CliWrap git runner.** A test can run real `git` in its repository, and git neither hangs, nor opens a window, nor picks up a setting of the machine.
  - **What was wrong.** libgit2 cannot set up every scenario, such as a rebase that stopped halfway. And a test that simply starts `git` can wait for ever for an editor, leave a process behind, or give another result on each machine, because it reads the developer's own settings.
  - **What changed.** `GitCli` runs git through the CliWrap package. Its design follows the test suites of MinVer, gitoxide and jj.
    - **Ending a call.** The test's cancellation token and a timeout both end it: git's whole process tree is killed, and the call waits until it is gone. CliWrap's softer way is never used, because on Windows it starts a helper program to send Ctrl+C. No Windows job object is used either, so the runner works on Linux too.
    - **A process that outlives git.** Killing the tree misses a child whose parent has already ended. Git is known to leave three such children: background maintenance, the fsmonitor daemon and a credential-cache helper. The settings below turn off the first two, and hiding the user's config the third.
    - **Reading the output.** Both output streams are read at the same time. A runner that reads one after the other hangs once line-ending warnings have filled the second. Git's input is empty and closed, so git never waits for it.
    - **The git on the machine.** A missing git, or one older than 2.32, fails the test and says to install or update it. It never skips the test, because nobody notices a skipped layer. Git 2.32 is the first version that reads `GIT_CONFIG_GLOBAL`; an older one would read the user's own config. CI prints `git --version` before the tests, so a failure after an update of the runner image can be traced to it.
    - **Environment variables.** Every inherited variable whose name starts with `GIT_` is removed first. Inside a git hook, `GIT_DIR` and `GIT_INDEX_FILE` would send the command to the repository of the hook. Then each call sets these:

      | Variable | Why |
      |---|---|
      | `GIT_CONFIG_NOSYSTEM=1`, `GIT_ATTR_NOSYSTEM=1`, `GIT_CONFIG_GLOBAL` set to the null device | Git does not read the settings of the machine and of the user. |
      | `XDG_CONFIG_HOME` set to an empty folder | The settings in the row above do not cover the user's global ignore and attributes files, and an ignore rule there changes what `git status` reports. |
      | `GIT_TERMINAL_PROMPT=0` | Git never asks for a password. |
      | `GIT_EDITOR=true`, `GIT_SEQUENCE_EDITOR=true` | `git commit` without `-m` and `git rebase -i` never wait for an editor, which on Windows can open a window. The price: no test can edit the steps of a rebase (T6.3). |
      | `GIT_OPTIONAL_LOCKS=0` | Without it, `git status` rewrites the index. |
      | `GIT_AUTHOR_*`, `GIT_COMMITTER_*` | A fixed name, email and date, so a commit is the same on every machine. |

    - **Settings, passed with `-c`:**

      | Setting | Why |
      |---|---|
      | `gc.auto=0`, `maintenance.auto=false` | No background maintenance starts. |
      | `core.fsmonitor=false` | That process outlives git and keeps the temporary folder locked. |
      | `init.defaultBranch=main`, `commit.gpgsign=false` | `git init` and `git commit` do the same on every machine and in every git version. |

  - **Proof.** `GitCliTests`. The first of them: after `git add`, libgit2 reads the file as added.
  - T9.19 made the runner a package, `GitAssertions.Testing`, and T11.6 made it start the real `git.exe` on Windows.
- [x] **T5.5 Git's own answer in script snapshots.** The expected file of a script scenario also shows what Git says about the same repository, so a reader sees at once whether the library agrees with it.
  - **What was wrong.** The file held only the `RunAll` result. Whether Git agrees was checked by hand, once, by whoever wrote the file, with the git on their machine.
  - **What changed.** After `RunAll`, the test asks git two questions about the same folder. Git's lines stand above the result, exactly as printed. For `Merge_conflict`:

    ```text
    git status --porcelain --untracked-files=all:
      UU readme.txt
    git ls-files -i -c --exclude-standard:
    ---
    IsHealthy: False
    Results (5):
    ...
    ```

    - `git status` shows untracked files (`??`), unstaged changes (`M` or `D` in the second column) and conflicts (`UU`, `AA`, `DU`, `UD`). With `--porcelain`, its format is the same in every git version and language. With `--untracked-files=all`, it lists untracked files one by one, as NoUntrackedFiles does.
    - `git ls-files` shows the tracked files that match an ignore rule, which `git status` does not show.
    - Nothing asks about an operation in progress, such as a rebase. Only the plain text of `git status` names one, and that text changes between git versions and is translated.
    - The line `---` ends git's part. Without it, a command that printed nothing would read as the first line of the result: `git ls-files -i -c --exclude-standard: IsHealthy: False`.
    - Asking changes nothing, because `GitCli` keeps `git status` from rewriting the index (`GIT_OPTIONAL_LOCKS=0`).
  - **Who compares the two.** A person, not the code. They do not match line by line: a staged change (`M ` or `A `) fails no check. A script whose two parts disagree is a finding, and so is one for which two git versions print different lines. Git's part is never edited to hide it, and the script is never skipped.
  - **Proof.** The script tests pass with git 2.56 on Windows, with git 2.34 on WSL, and on the three systems of CI.
- [x] **T5.6 Script instructions for spaces, more lines, and line endings.** A script can write every file that the scenarios of T5.2 and T5.3 need.
  - **What was wrong.** `echo <content> <path>` writes one word and a line break. So no script could write a CRLF file, a line with a space such as `* text=auto`, or a second ignore rule.
  - **What changed.** Quotes, and three more instructions. They run inside the test, so nothing has to be installed:

    | Instruction | What it does |
    |---|---|
    | `echo "* text=auto" .gitattributes` | Content in double quotes may hold spaces, but no double quote. |
    | `append !bin/keep.txt .gitignore` | Adds a line to the end of a file. It creates the file and its folder when they are missing. |
    | `unix2dos <path>`, `dos2unix <path>` | Writes the file again with every line break as CRLF, or as LF, and nothing else changed. A file that already has those line breaks is written again too, so it gets a new time, as a file that was saved unchanged does. |

    A line that makes no sense, such as one with an unclosed quote, stops the test and names the script and the line.
  - **Why not a real shell.** `>`, `>>` and wildcards would have changed the scripts that were already there, and a reader would expect more of a shell than a small parser can do.
  - **Proof.** `GitScriptTests`.
- [x] **T5.2 Line endings against real Git.** Real Git confirms what NoUnstagedChanges says when Git converts line endings, as Git for Windows does with `core.autocrlf=true`.
  - **What was wrong.** Two unit tests covered it, `NoUnstagedChanges_LineEndingsChangedWithAutoCrlf_FailsAsModified` and `NoUnstagedChanges_CrlfFileSavedUnchangedWithAutoCrlf_IsHealthy`. They show what libgit2 answers, not whether Git agrees.
  - **What changed.** The same two cases as scripts. In both, a file with CRLF line endings is committed first:
    - `Autocrlf_file_rewritten_with_lf`: the file is then written with LF. `git status` lists it as modified, because its size is not the one Git remembers, although `git diff` prints no change (git 2.56.0). The check fails too.
    - `Autocrlf_file_saved_unchanged`: the file is saved with the same bytes. Git reads it again, turns its CRLF into LF, and finds what was committed. The check passes.
  - **Proof.** In both verified files, git's part and the result agree.
- [x] **T5.7 Line endings set by `.gitattributes` and `core.autocrlf=input` against real Git.** The cases of T5.2, for the other usual ways to set line endings: `* text=auto` in `.gitattributes`, as in the Visual Studio template, and `core.autocrlf=input`, as on Linux and macOS.
  - **What changed.** Six scripts. In each, a file with CRLF line endings is committed first:

    | Script | Setting | What happens to the file | `git status` |
    |---|---|---|---|
    | `Text_auto_file_rewritten_with_lf` | `* text=auto` | written with LF | modified |
    | `Text_auto_file_saved_unchanged` | `* text=auto` | saved unchanged | clean |
    | `Eol_crlf_file_rewritten_with_lf` | `*.txt eol=crlf` | written with LF | modified |
    | `Autocrlf_input_file_rewritten_with_lf` | `core.autocrlf=input` | written with LF | modified |
    | `Autocrlf_input_file_saved_unchanged` | `core.autocrlf=input` | saved unchanged | clean |
    | `Text_auto_added_after_crlf_commit` | `* text=auto`, added after the file was committed | saved unchanged | clean |

    The last one was the likeliest to differ. The committed version itself holds CRLF there, and Git leaves such a file alone until someone runs `git add --renormalize`. libgit2 does the same.
  - **Proof.** The check agrees with git in all six, with git 2.56.0 and 2.34.1.
- [x] **T5.3 Ignore rules against real Git.** Real Git confirms which tracked files match an ignore rule, the question of NoTrackedIgnoredFiles.
  - **What changed.** Nine scripts. Git's answer comes from `git ls-files -i -c --exclude-standard`.

    | Script | What happens | The check lists |
    |---|---|---|
    | `Committed_before_ignore_rule` | `debug.log` is committed, then `*.log` is ignored | `debug.log` |
    | `Force_added_file` | `*.log` is ignored, then `git add -f debug.log` | `debug.log` |
    | `Tracked_folder_then_ignored` | files in `bin/` are committed, then `bin/` is ignored | `bin/ (3 files)`, the folder as one entry |
    | `Ignored_files_removed_from_index` | the fix is applied: `git rm -r --cached`, then a commit | nothing |
    | `Rule_in_info_exclude` | the rule is in `.git/info/exclude`, the ignore file of this clone alone | `debug.log` |
    | `Rule_in_core_excludes_file` | the rule is in the file that `core.excludesFile` names, by a path relative to the root of the repository | `debug.log` |
    | `Negated_rule_keeps_one_log` | `*.log`, then `!keep.log` | `debug.log`, but not `keep.log` |
    | `Negated_rule_keeps_one_file_in_folder` | `bin/*`, then `!bin/keep.txt` | `bin/app.dll`, and not the folder, because `bin/keep.txt` stays |
    | `Negated_rule_under_ignored_folder` | `bin/`, then `!bin/keep.txt` | `bin/ (2 files)`, with `keep.txt` |

    The last one is a well-known trap: `!bin/keep.txt` looks as if it kept the file, but [a file cannot be brought back when its folder is ignored](https://git-scm.com/docs/gitignore).
  - **Proof.** The check agrees with git in all nine, with git 2.56.0 and 2.34.1. T9.22 found `!` rules that libgit2 does read wrongly, and gives them back.
- [x] **T5.4 Operations left in progress by real Git.** Real Git confirms what the checks say about an operation that stopped halfway, and about one that was finished.
  - **What changed.** Eight scripts, next to `Merge_conflict`, which was there already:

    | Script | What happens | What fails |
    |---|---|---|
    | `Rebase_conflict` | `git rebase` stops on a conflict | NoConflicts and NoOperationInProgress |
    | `Rebase_apply_conflict` | the same with `git rebase --apply` | both |
    | `Rebase_conflict_resolved` | the same conflict, resolved and continued | nothing |
    | `Cherry_pick_conflict` | a cherry-pick of one commit stops on a conflict | both |
    | `Revert_conflict` | a revert of one commit stops on a conflict | both |
    | `Delete_modify_conflict` | one branch deletes a file, the other edits it, and `git merge` stops | both |
    | `Merge_resolved_not_committed` | the conflict of a merge is resolved and staged, but not committed | NoOperationInProgress |
    | `Stash_pop_conflict` | `git stash pop` stops on a conflict | NoConflicts, because a stash leaves no operation open |

  - **Three kinds of rebase.** Each leaves other files in `.git`, and libgit2 has a name for each: `RebaseInteractive` for a plain `git rebase`, `Rebase` for `git rebase --apply`, and `RebaseMerge` for LibGit2Sharp's own rebase, which the unit tests use (git 2.56.0). The check calls all three a rebase, and each has a test.
  - **Proof.** In every verified file, git's part and the result agree. A cherry-pick or a revert of several commits is T6.1, and an aborted merge is T6.4.

## Phase 6: Accurate messages

Messages that mislead nobody. Each task gave a name to a state that the checks reported only in general words, or corrected advice that did not fit. A state that libgit2 cannot set up is made with real Git (Phase 5), never by writing Git's own files by hand.

- [x] **T6.1 Multi-commit cherry-pick and revert.** When `git cherry-pick A B` or `git revert A B` stops on a conflict, the message names the cherry-pick or the revert, and its commands.
  - **What was wrong.** libgit2 has names of their own for these two, `CherryPickSequence` and `RevertSequence`. The check knew only those of a single commit, so it printed its general message:

    ```text
    NoOperationInProgress: a Git operation (CherryPickSequence) is in progress.
    Fix: run "git status" to see how to finish or abort it.
    ```

  - **What changed.** Both now give the same message as for a single commit.
  - **Proof.** The scripts `Cherry_pick_sequence_conflict` and `Revert_sequence_conflict`. They need real Git, because libgit2 cannot pick or revert several commits in one go.
  - Still missed: a conflict that was finished with `git commit` while more commits wait (T9.32).
- [x] **T6.2 Bisect.** A bisect that nobody ended is named, with the command that ends it, `git bisect reset`. A bisect searches for the commit that broke something, and until it ends, an old commit is checked out. Before this task the check printed its general message (see T6.1). Proof: the script `Bisect_in_progress`, with real Git, because libgit2 has no bisect.
- [x] **T6.3 Operations stopped without a conflict.** The message no longer sends the reader looking for conflicts that do not exist.
  - **What was wrong.** The Fix began with "once all conflicts are resolved and staged". But an operation can stop without one: `git merge --no-commit` stops before it commits, and an interactive rebase stops at an `edit` step, or when a command given with `--exec` fails.
  - **What changed.** "all" became "any", for every operation:

    ```text
    NoOperationInProgress: a rebase is in progress.
    Fix: once any conflicts are resolved and staged, run:
      git rebase --continue
    ```

    T9.25 changed the command later. One wording serves both cases, because the check cannot tell them apart: libgit2 reports a merge as `Merge` and a plain rebase as `RebaseInteractive`, with a conflict or without. When there is one, NoConflicts reports it and says to resolve it, so nothing is lost.
  - **Proof.** A unit test of `merge --no-commit`, on two branches that both have new commits, because a fast-forward leaves nothing in progress. And the script `Rebase_exec_fails`: `git rebase -x "exit 1" main` stops even when the branch is already up to date with `main` (git 2.56.0 and 2.34.1). It does not use an `edit` step, because no test can edit the steps of a rebase (T5.1).
- [x] **T6.4 Aborted operation passes.** Two tests show that an operation leaves nothing to report once it is aborted: a rebase, aborted with LibGit2Sharp's `Rebase.Abort()`, and a merge, aborted with `git merge --abort`. The merge is a script, `Merge_conflict_aborted`, because LibGit2Sharp cannot abort one.
- [x] **T6.5 Unborn HEAD.** A repository without a commit, as `git init` leaves it, passes every check and `RunAll`. Git calls this state an unborn `HEAD`: a branch is checked out, but it has no commit yet. The library was right already, and only NoConflicts had a test for it. Proof: a test for each other check and for `RunAll`, on `TempRepo.CreateUnborn`.
- [x] **T6.6 Intent-to-add.** A file recorded with `git add -N` gets a name of its own in the message, and no advice that would empty it.
  - **What was wrong.** `git add -N notes.txt` announces a new file: Git puts it into the index, but without its content. The check called it `modified` and offered `git restore`, which then overwrote the file with that empty content. Git reported no error, and the check still failed.
  - **What changed.** The file is listed as `new (intent to add)`, close to git's own words, `new file`. Only `git add` is offered:

    ```text
    NoUnstagedChanges: 1 file has unstaged changes.
      new (intent to add): notes.txt
    Fix:
      git add -- notes.txt
    ```

    When an edited file is listed too, the line about discarding changes comes back, for that file.
  - **How the check knows.** LibGit2Sharp does not show the mark that `git add -N` sets. So the check goes by the state of the file: it is not in the last commit, it is empty in the index, and it has changed on disk.
    - An empty file that was staged with a plain `git add`, and written afterwards, looks the same. It gets the same name, which is not quite right for it. The advice is right: `git restore` would empty that file too.
    - An empty file recorded with `git add -N` is missed, although `git status` shows ` A empty.txt`. It cannot be told from an empty file staged with `git add`, which is healthy, and it has no content to lose. This gap is accepted.
  - **Proof.** The scripts `Intent_to_add_file`, `Intent_to_add_next_to_edited_file` and `Intent_to_add_empty_file`, whose comment explains the gap. The unit tests stage an empty file, which libgit2 reads in the same way. Measured with git 2.56.0.

## Phase 7: Security

What happens with a file name that a shell would run, a repository that names programs for Git to start, and a GitHub Action that changes under our feet. What the library protects against, and what it does not, is in the spec (Security).

- [x] **T2.3 Shell-safe paths and output limits.** A file name can neither turn an offered command into another one, nor flood the output.
  - **What was wrong.** A file name can hold almost any character. For a file named `$(touch pwned).txt`, the Fix would be `git add -- "$(touch pwned).txt"`, and a shell runs `touch pwned`, also inside the quotes. A name with a line break looks like two files, and one with a control character can change what the terminal shows.
  - **What changed.**
    - **Unsafe names.** A path with a character that means something to a shell or to git, such as `$`, a backtick, `;`, `&`, `|`, `%`, a quote, `*` or a `:` in front, is listed, but no command takes it. A note below the commands names it, to be handled by hand. When every path is unsafe, there is only the note.
    - **Invisible characters.** A line break, a tab, the escape character and the ones that reverse the direction of the text print as `\n`, `\t`, `\u{001B}` and `\u{202E}`, and a backslash as `\\`. So an entry always stays on one line.
    - **Long paths.** A path of more than 200 characters prints as its first 100, `...` and its last 60, and no command takes it.
    - **Long messages.** A message of more than 16,000 characters is cut after a full line, and ends in `  ...message truncated.`
    - `Files` still holds every path, whole and unchanged.
  - **Proof.** `FailureMessageSafetyTests`, on results written by hand, because Windows cannot store most of these names.
- [x] **T2.4 Hostile-repo safety.** Tests show that the library never runs a program because the repository it reads asks for it.
  - **What was wrong.** A repository can name programs for Git to run: hooks, filters that convert a file as it is read or written, and a file system monitor (fsmonitor) that tells Git what changed. libgit2 runs none of them, but no test would have noticed if that changed.
  - **What changed.** Only tests. `CommandTraps` sets six traps in a repository: the hooks `pre-commit` and `post-checkout`, both halves of a filter, the one that converts a file on its way into Git and the one for the way back (`clean`, `smudge`), a filter that keeps running (`process`), and `fsmonitor`. Each trap creates a file named after itself when it runs.
    - **The control tests** run real git and see each trap work. A trap that is built wrong never works, and the safety test would then pass for nothing.
    - **The safety test** opens the same repository with the library, calls `RunAll()`, and finds none of these files. It says nothing about the results of the checks, which their own tests pin.
    - **Owner validation.** libgit2 refuses a repository that belongs to another user (`safe.directory`). The setting is shared by the whole process, and a test shows that the library leaves it on. The refusal itself is not tested, because a repository of another user needs root or admin rights to set up.
  - **What building the traps showed** (git 2.56 and 2.34.1):
    - Git runs a filter's `process` command instead of its `clean` and `smudge`, so the `process` trap has a filter and a file of its own.
    - `GitCli` turns fsmonitor off with `-c`. The trap passes its own `-c core.fsmonitor=<hook>` after that, and the last one wins. Git runs the hook from the root of the repository, so its path can be relative and needs no quotes.
    - The `process` trap answers git with a line that git does not expect. If it said nothing at all, git 2.34.1 would stop with `fatal: the remote end hung up unexpectedly` before the other traps have run. Git 2.56 only reports an error.
  - **Proof.** `RepositoryCommandsTests`. What the library never runs is in the README (Security).
- [x] **T7.1 Supply chain: SHA-pinned actions.** Nobody outside this repository can change what its CI runs.
  - **What was wrong.** The workflows named each GitHub Action by a tag, such as `actions/checkout@v7`. A tag is a pointer, and whoever controls the action's repository can move it. Every run then executes other code, with no change here. In March 2025 the tags of `tj-actions/changed-files` were moved to a malicious commit (CVE-2025-30066).
  - **What changed.** Each action is named by the full SHA of a commit, which cannot be moved, with its release in a comment: `uses: actions/checkout@<40 hex digits> # v7.0.1`. Dependabot (T7.2) reads that comment, and moves the SHA and the comment together.
    - The SHA of a release comes from `gh api repos/actions/checkout/commits/v7.0.1 --jq .sha`, with the full version. For a tag that is an object of its own (an annotated tag), this gives the SHA of the commit, and not that of the tag, which cannot be pinned.
    - It is always read from the action's own repository. GitHub also serves the commits of every fork under the original's name, so a SHA copied from somewhere else can run the code of a fork.
  - **Not covered.** A pin covers the action itself, but not what the action downloads, such as the .NET SDK. There are no NuGet lock files; the spec (Security, Supply chain) says why.
  - **Proof.** A green CI run with every `uses:` pinned. T7.11 added a test that keeps it so.
- [x] **T7.2 Dependabot.** New versions of NuGet packages and of GitHub Actions arrive as pull requests, checked once a week (`.github/dependabot.yml`).
  - The analyzer packages come together in one pull request. A new version often adds warnings, which fail the build, and so they are fixed once.
  - `Verify.XunitV3` is left out. It is pinned to `[32.0.0]`, its last free version, and Dependabot would propose the next one every week.
  - A fix of libgit2 arrives the same way, inside a new LibGit2Sharp.
  - Security alerts and security updates are switched on in the settings of the repository on GitHub, and not in the file.
  - Proof: Dependabot's first check ran, and its first pull request for a package changed `Directory.Packages.props`, where the versions are.
- [x] **T7.7 A destructive alternative is said in words, never given as a command.** The message offers no command that destroys work.
  - **What was wrong.** NoUntrackedFiles offered `git clean -f`, which deletes the files, and NoUnstagedChanges offered `git restore`, which overwrites the edits. Neither can be undone, because Git never stored that content. An agent told to make the tests green may run whichever line passes fastest.
  - **What changed.** Both commands are gone. The last line of the message says what can be done, warns that it cannot be undone, and says that an agent may need a person to confirm it:

    ```text
    NoUntrackedFiles: 2 untracked files found.
      docs/my notes.md
      tmp/notes.txt
    Fix:
      git add -- "docs/my notes.md" tmp/notes.txt
    Or ignore them: add the paths to .gitignore.
    Or delete them, if they are not needed. Deleting cannot be undone, so an agent may need a person to confirm it.
    ```

    - For NoUnstagedChanges the last line is: `Or discard the changes, if they are not needed. Discarding cannot be undone, so an agent may need a person to confirm it.` It is left out when every file is `new (intent to add)`, because discarding such a file empties it (T6.6).
    - The line names no command, so an agent is not pointed at a broader one either, such as `git clean -fd`.
    - T9.8 added a sentence to the line about `.gitignore`.
  - **Proof.** The snapshot tests of both checks, the scripts' too.
- [x] **T7.10 Rename `GitAssertions.ThisRepository.Tests` to `GitAssertions.Architecture.Tests`.** The name of the project says what it holds: rules about this repository, and not tests of the library.
  - It is the usual name for such a project, so a rule copied from another repository lands in the same place. The class `ThisRepositoryTests` keeps its name, because it runs the library's checks on this repository.
  - The project does not hide the machine's Git settings from libgit2, because a check of a real repository needs those that `git status` reads. A rule that needs them hidden belongs in `GitAssertions.Tests`.
  - Proof: the analyzer build is clean, the tests pass on Windows and on WSL, and `git log --follow` shows the history of `ThisRepositoryTests.cs` through the rename.
- [x] **T7.11 A test keeps every action pinned.** A line such as `uses: actions/upload-artifact@v4` fails a test before anyone commits it.
  - **What was wrong.** T7.1 pinned the actions, but nothing stopped a person, or an agent that copies an example, from adding a new one by its tag. Dependabot does not help: it moves a pinned SHA, and leaves a tag a tag.
  - **What changed.** `WorkflowPinTests` reads every `.yml` and `.yaml` file under `.github/`, and checks the value of each `uses:`. One in a comment or in a `run:` script does not count. Three forms pass:

    | Form | Why |
    |---|---|
    | `<owner>/<repo>[/<path>]@<40 hex digits> # v1.2.3` | A commit cannot be moved. Dependabot reads the comment. |
    | `./<path>` | It is this repository's own code. |
    | `docker://<image>@sha256:<64 hex digits>` | The digest names one exact image. |

    - The failure lists each bad line as `<file>:<line>: uses: <value>`, and says how to pin it.
    - A rule that finds nothing passes for ever. So the test also fails when it reads no `uses:` at all, for example after the folder was renamed.
    - The test is one file, made to be copied into other repositories. Its header names what it needs, such as the YamlDotNet package.
  - **Proof.** Tests of the rule itself, on good and bad lines, and the test of this repository's own workflows.
- [x] **CI read-only token.** The token that GitHub gives to a workflow can only read the repository (`permissions: contents: read`), so nothing that runs in CI can change it. One job may do more: CodeQL also gets `security-events: write`, to upload its results. Proof: a green CI run with these permissions.
- [x] **T7.12 `Open` refuses a repository that names a network path (removed by T8.15).** Windows can send the user's credentials to the server of a path such as `\\server\share`, and a repository's own files can name such a path. So `Open` read the Git config, the files it includes, `.git/objects/info/alternates` and a `.git` file by itself, and threw an `ArgumentException` when one of them did. That took a reader for Git's config format. T8.15 removed all of it, and says why.

## Phase 8: Release 0.3, a test package

The smallest step to a package that a project can try: packed, tagged, and kept in a local folder feed, not on nuget.org.

- [x] **T8.1 Linux and macOS CI legs.** CI builds and tests on Windows, Linux and macOS, so a mistake that shows on one of them only is found before anyone hits it. The job in `ci.yml` runs once for each, and one that fails does not stop the others (`fail-fast: false`). A test that depends on how one platform behaves is written for each, or skipped where it does not apply, with the reason in its header (spec, Platforms). Proof: a green CI run on all three.
- [x] **T8.2 NuGet package.** Another project can install the library as a package. The details, with their reasons, are in the spec (Packaging).
  - The package needs .NET 11 or later. .NET 11 is supported until November 2028, [as long as .NET 10](https://learn.microsoft.com/dotnet/core/releases-and-support), the LTS release. LibGit2Sharp sets no limit of its own, because it is built for .NET 8.
  - The doc comments are in the package, so they show in the IDE of whoever uses it. With SourceLink and a symbols package, a debugger can step into the source.
  - The version is given when the package is made (`-p:Version=0.3.0`), so no file holds a release number.
  - The README has a usage example, and names the LibGit2Sharp version. A project that uses LibGit2Sharp too gets one version for both.
  - Proof: CI makes the package on every run, so a change that breaks it is seen long before a release. NuGet Package Explorer's health check shows SourceLink and a deterministic build.
- [x] **T8.15 Remove the network-path refusal and its config reader (T7.12).** The library trusts the repository it checks as much as building that repository does.
  - **What was wrong.** T7.12 made `Open` refuse a repository whose files name a network share. That protected nobody, and turned good repositories away:
    - The checks run in the tests of the repository they check. So it is built first, and the build runs its code with the user's rights. Whoever can write a hostile `.git/config` there, or commit a `.gitignore` that is a link, can write a build target instead.
    - Git reads the same config before the library does, whenever an IDE or a shell prompt runs `git status`. In a test, `git config --get` read a value from a file on `//localhost/C$/...` that `include.path` named. Git also runs commands that the config names (`core.fsmonitor`, `core.hooksPath`), which libgit2 never does.
    - Windows itself can stop sending credentials to a share, for every program at once: from Windows 11 24H2, `Set-SmbClientConfiguration -BlockNTLM $true` [blocks NTLM](https://learn.microsoft.com/windows-server/storage/file-server/smb-ntlm-blocking).
    - A repository can name a share on purpose, such as a clone made with `git clone --reference` to a mirror there.
  - **What changed.** The refusal, the config reader and their tests are gone. The spec says what the library trusts, and why (Security, Untrusted repositories and libgit2). File names are still not trusted (T2.3). They can come from outside the commits, such as from a download, an unpacked archive or generated files, and people paste the offered commands into a shell.
  - **Proof.** Nothing in `src` or `tests` names the deleted classes, and the other tests pass on Windows and on WSL.
- [x] **T8.16 The docs name only realistic threats.** After T8.15 the spec and the README no longer describe the checked repository as an attacker. For example, the reason for shell-safe paths was that a repository "may be hostile". The real reasons stand there now: a command is pasted into a shell, a file name can come from outside the commits, and an ordinary name can hold a space or a letter such as `ł`, which the command has to quote. Proof: `git grep -n -i "may be hostile" -- README.md docs/specification.md src` finds nothing.
- [x] **T8.17 Release 0.3.0 to a local folder feed.** A project can try the library before 1.0, without a release on nuget.org.
  - **Why a folder.** Nothing has to be hidden on nuget.org later, and there is no API key to keep.
  - **What changed.** The release commit is tagged `v0.3.0` and packed with `dotnet pack src/GitAssertions -c Release -p:Version=0.3.0 -o <folder>`. A project that tests it commits the package in its own `nuget-local/` folder and names that folder in its `nuget.config`, so its CI needs no password. The file to copy, and why the folder is not called `packages/`, are in the spec (Packaging).
  - **A version is packed once.** NuGet keeps the first package of a version in a cache on every machine, so a changed package with the same version is never seen. A fix ships as 0.3.1.
  - **Proof.** A project that tests the library restores 0.3.0 from its folder, on a developer's machine and on CI, and a test there passes `RunAll`.

## Phase 9: Before 1.0

The most urgent tasks. T9.41 has the order of those that go into the next release. Publishing to nuget.org becomes a task here once what starts it is decided. The measurements behind T9.21 to T9.26, T13.16 and T13.17 are in the [review](review-2026-12-25.md).

- [x] **T9.8 The message says to ignore a file that holds a password or a key.** An agent that is about to paste the offered command reads, one line below it, which files do not belong in it.
  - **What was wrong.** For an untracked `.env` next to `tmp/notes.txt`, NoUntrackedFiles offers `git add -- .env tmp/notes.txt`. Nothing in the message said that a file with passwords in it should not be added.
  - **What changed.** The line about `.gitignore` has a second sentence, and the README says that the library does not look for secrets and names a kind of tool that does:

    ```text
    Or ignore them: add the paths to .gitignore. Do this for any file with a password or a key in it.
    ```

  - **Left as it is.** The command still offers every file, `.env` too. Leaving secrets out of it would need a list of names, and such a list is a guess: it misses `appsettings.Production.json`, and takes an `.env` that a project commits on purpose for a secret. A check here asks only what Git can answer exactly. Finding secrets is the work of a secret scanner (spec, Non-goals).
  - **Proof.** The verified file of every test with an untracked file changed in this one line, the scripts' too.
- [x] **T9.9 Aborting is said in words, not offered as a command (together with T9.25).** An agent that wants green tests no longer finds a ready command that throws away the work done so far.
  - **What was wrong.** A merge that stopped on a conflict gave this message:

    ```text
    NoOperationInProgress: a merge is in progress.
    Fix: once any conflicts are resolved and staged, run:
      git merge --continue
    Or abort it:
      git merge --abort
    ```

    The last line makes the check pass at once, so it was the quickest one to paste. But it throws away every conflict resolved so far, and git's documentation warns that it cannot always bring back changes that were not committed before the merge. After `git rebase --abort`, `git cherry-pick --abort` or `git revert --abort`, the work done in between can be found only through the reflog, git's local list of the commits you were on.
  - **What changed.** A step that throws work away is said in words and never given as a command, as T7.7 did for `git restore`. The last two lines of the message became one:

    ```text
    Or abort it, if it is not wanted. Aborting throws away the conflict resolutions made so far, so an agent may need a person to confirm it.
    ```

    `--continue` stays a command. So does `git bisect reset`, which loses nothing.
  - **Proof.** The verified file of every operation in progress changed in these lines only, 16 files with those of the scripts.
- [ ] **T9.13 The README explains the surprises of running the checks in your own tests.** Each of them looks like a bug in the library until you know the reason.
  - **What changes.** A new section for users, with a short point for each:
    - **Not beside other tests.** Other tests write files while they run (snapshots, coverage, logs, test databases), so NoUntrackedFiles beside them fails now and then. Put the Git checks into an xUnit collection with `DisableParallelization = true`, which runs after the parallel tests. This repository needs none: its tests write only `.received.txt` files, which are ignored.
    - **Another machine can give another answer.** The checks follow the machine's Git settings, as `git status` does: `core.autocrlf`, the global ignore rules and `core.excludesFile`, `core.longpaths`, `safe.directory`.
    - **`Open` throws in a container** when the checkout belongs to another user. `git config --global --add safe.directory <path>` fixes it.
    - **Some changes are hidden from Git, and so from the checks.** One is an edit to a file marked `assume-unchanged` or `skip-worktree`. Another, on Windows, is a rename that changes only letter case and was made outside Git; `git mv Readme.md README.md` does it right.
    - **A `Timeout` does not stop a hang inside libgit2.** Native code is not interrupted, so the call keeps its thread, and the test host, alive.
    - **Every run is slow after a copy.** Run `git status` once after copying a repository, or after opening it from WSL. Until then the index is stale, and every run reads every file again: 5.2 s instead of 0.3 s on 1,027 files, measured before T11.4 halved it, so measure it again. The checks write nothing, so they cannot repair that. When Windows and WSL share the folder, `git status` on one side makes the index stale for the other, so give WSL a copy on the Linux disk.
    - **`git commit -a` with the checks in a pre-commit hook.** They report a change as `modified` although it goes into the commit, because git keeps the new index in another file until the hook has run. After `git add` and a plain `git commit` they do not.
    - T9.26 adds one more: the Git features that libgit2 reads wrongly, or not at all.
  - **Proof.** Each command in the section is run once, and does what the section says.
- [x] **T9.14 A test shows that the checks write nothing.** The README promises that the library never changes a repository, but a check could rewrite a file under `.git` and every test would still pass.
  - **What was wrong.** `ReadOnlyTests` compared only the names of the files under `.git` before and after `RunAll`. If a check rewrote `.git/index`, the name would stay the same, and so would the test's answer.
    - **How it could happen.** The index remembers the timestamp and size of each file. When a file has a new timestamp but the same content, `git status` rewrites the index to remember the new timestamp. libgit2 1.8.6, which we use today, does not do that unless asked, so the promise holds. [libgit2 2.0](https://github.com/libgit2/libgit2/releases/tag/v2.0.0) does it by default. `NoUnstagedChanges` reads the status, so a LibGit2Sharp built on libgit2 2.0 could break the promise, and no test would fail.
    - **Which version is which.** libgit2 is the C library inside the `LibGit2Sharp.NativeBinaries` package, and the package has version numbers of its own: package 2.0.324 holds libgit2 1.8.6, not 2.0.
  - **What changed.** Only the tests in `ReadOnlyTests`, not the library. They compare the content of the files too:
    - The repository has an untracked file, an unstaged edit, a staged change, an ignored file, and a committed file with a new timestamp and the same content. Without the last one, nothing would make libgit2 2.0 rewrite the index, and the test could pass for nothing.
    - The test hashes every file under `.git` (path and content) before the first `Open`, and again after each check, `RunAll`, and `RunAll` with `MustBeIgnored` have run. The two sets of hashes must be equal.
    - It asserts nothing about the results of the checks, the exception that AGENTS.md makes for such a test.
  - **Proof.** A second test lets real git refresh the index of the same repository between the two sets of hashes, with `git update-index -q --refresh`. The hash of the index changes, and no other.
- [ ] **T9.16 An error says where it happened and what to do next.** Today the user gets one line from libgit2 and has to work out the rest.
  - **What is wrong.** When libgit2 cannot read something, the check throws with libgit2's text alone, such as `path too long: '<path>'`. It names neither the check nor a way out.
  - **What changes.** The message names the repository's path and the check, then the next step where one is known, and ends with libgit2's text. Spec first (Public API). The known cases:

    | What happened | libgit2's text | Next step |
    |---|---|---|
    | Windows: an untracked path has more than 260 characters, as in a deep `node_modules` or in test output | `path too long: '<path>'` | `git config core.longpaths true`. libgit2 then reads the path. |
    | Windows: another program holds a changed file open | `could not open '<path>': The process cannot access the file because it is being used by another process.` | Run the check again. |
    | A file is written while the check reads it | `could not read (expected 12 bytes, read 0)` | Run the check again. |
    | The folder was deleted after `Open` | `Path '<path>' doesn't point at a valid Git repository or workdir.` | None. |

    For a path that is too long, the check keeps throwing. `git status` only warns and skips the folder, but skipping would hide the untracked file that the check exists to find.
  - **A wrong reason, fixed too.** A path of more than 200 characters is left out of the Fix, and the note says that it has characters that are unsafe in a shell, although only its length is the problem. After this task the note says which of the two it is.
  - **Proof.** Value tests, and the test that pins today's text changes:
    - A deleted folder: the message names the path and the check.
    - A long path, and a file held open with `FileShare.None`: the message names the next step. Both run on Windows only. The changed file must keep its size, because libgit2 reports a file of another size as modified without opening it.
    - A file written while it is read depends on timing, so only the step from libgit2's text to our message is tested.
- [x] **T9.18 The test folders on a Dev Drive, measured.** With the temporary folders on a Dev Drive, the tests run in about half the time: 11.7 s instead of 21.7 (273 tests, on one commit).
  - **What was wrong.** The CPU was the limit. On a laptop (i5-10210U, 4 cores, 8 threads) with nothing else running, `GitAssertions.Tests` took 27.3 s for the 359 tests it had, with about 7.4 of them running at any moment. The script tests took 65% of the time of all tests, and a git call that takes 80 ms by itself took 400 to 600 there. Every test writes a new repository under `%TEMP%`, and Defender scans each file as it is written.
  - **What changed.** Only the machine: `%TEMP%` is on a [Dev Drive](https://learn.microsoft.com/windows/dev-drive/) now, a Windows volume on which Defender scans a file after it is opened, and not while. It still scans every file. An exclusion in Defender would scan none of them, so it was not used.
- [x] **T9.19 The git CLI runner becomes a package, `GitAssertions.Testing`.** Another project whose tests run git can use the runner of T5.1, instead of writing its own.
  - **What was wrong.** One project had written its own, and it lacked two things that this one had learned: git must never wait for a person, at an editor or a password prompt, and a git that is too old must fail the test.
  - **What changed.** `GitCli` and `GitRun` moved to `src/GitAssertions.Testing` and became public.
    - What tied them to the tests of this repository became a parameter: the name, the email and the date of a commit (`GitSignature`), and the caller's cancellation token.
    - The package brings no other package but CliWrap. Its README says what a call guarantees, and CI packs it too.
  - **Proof.** Every test passes as before. Two are new: a commit carries the name and the time zone that the caller gave, and a caller who cancels gets an `OperationCanceledException`, not a `TimeoutException`.
- [x] **T9.20 Release GitAssertions.Testing 0.1.0 to the local folder feed.** The second package can be tried in the same way as the first (T8.17).
  - Its tag is `testing-v0.1.0`, beside the library's `v0.3.0`, because each package has a version of its own. It was packed with `dotnet pack src/GitAssertions.Testing -c Release -p:Version=0.1.0 -o <folder>`.
  - Proof: a project that builds its test histories with git restores 0.1.0 from its `nuget-local/`, runs every git command through `GitCli`, and its tests pass.
- [x] **T9.21 The message also offers to keep a committed file that matches an ignore rule.** The only command it offered deletes the file from everyone else's disk.
  - **What was wrong.** `src/Debug/` holds source code and is committed, and `.gitignore` has the usual rule `[Dd]ebug/`. The check said:

    ```text
    NoTrackedIgnoredFiles: 1 tracked path matches ignore rules.
      src/Debug/ (1 file)
    Fix (the files stay on disk), then commit:
      git rm -r --cached -- :/src/Debug/
    ```

    The files stay on disk only for the person who runs this. Once it is committed, the next `git pull` deletes them for everyone else. And often the rule is wrong, not the file: 8 of 12 popular .NET repositories with a clean `git status` fail this check, and on Serilog the command would stop tracking a source file ([review](review-2026-12-25.md)).
  - **What changed.** For a committed file, the message shows how to find the rule and how to keep the file, and says in words how to stop tracking it (`NoTrackedIgnoredFilesFixes`):

    ```text
    NoTrackedIgnoredFiles: 1 tracked path matches ignore rules.
      src/Debug/ (1 file)
    See which rule matches:
      git check-ignore -v --no-index -- :/src/Debug/
    If it belongs in the repository, keep it: add !/src/Debug/ to .gitignore, below that rule.
    Or stop tracking it with git rm --cached, then commit. The next pull deletes it from everyone else's disk, so an agent may need a person to confirm it.
    ```

    - `git check-ignore` answers with the file, the line and the rule: `.gitignore:1:[Dd]ebug/`. It gets the folder with its last slash, so that it names the rule also when the folder is gone from disk. The review wanted the slash left out, because git had named a blank line of a `.gitignore` with CRLF line endings. That did not happen again with git 2.56.0 or 2.34.1.
    - A file that is staged and not committed yet keeps the old command, which harms nobody. A folder with a committed file in it counts as committed.
    - With several committed entries, the message gives one rule as an example, so that the reader decides about each.
  - **Not covered,** as the spec says: a rule in a deeper `.gitignore`, which a `!` rule in the root one does not beat, and a file that a merge brings in, or a committed one renamed to an ignored path, which count as staged.
  - **Proof.** Snapshot tests: a committed file, a committed folder, a committed and a staged one together, a folder with both in it, and a name with brackets, which is not written as a rule.
    - The staged file by itself is a script, `Force_added_file_left_staged`: `git add -f .env` past a rule, and no commit. The older tests of a forced file commit it, so none would notice if the check began to wait for the commit, and the secret would be in the history by then.
    - One test follows the advice for `src/Debug/` and is healthy after it, which T9.22 made possible: libgit2 alone drops this `!` rule.
    - Real git runs both commands as printed, in a subfolder, and names the rule of a folder that is gone from disk.
- [x] **T9.22 Give dropped `!` rules back.** A tracked file in a folder that a `!` rule brings back is no longer reported by mistake, and a new file there is no longer missed.
  - **What was wrong.** These two rules ignore every `bin` folder but `tools/bin`:

    ```text
    [Bb]in/
    !/tools/bin/
    ```

    libgit2 drops a `!` rule when it finds no earlier rule in the same file that this one takes something back from, and it does not see that `[Bb]in/` is such a rule. So NoTrackedIgnoredFiles reported the tracked files in `tools/bin/`, and NoUntrackedFiles said nothing about new ones there. The bug is [reported](https://github.com/libgit2/libgit2/issues/7284), and a [fix](https://github.com/libgit2/libgit2/pull/7339) is open but not merged.
  - **What changed.** Before it asks libgit2, the library adds the rules again, in memory (`Ignore.AddTemporaryRules`).
    - From the first `!` rule on, it adds every rule, in Git's order, and not only the dropped ones. A rule in memory beats every file, so a deeper rule that ignores the path again would lose otherwise.
    - Each `!` rule comes right after the rule it needs, such as `/tools/bin/` and then `!/tools/bin/`, so libgit2 keeps it. The first of the two decides nothing. The [prototype](review-2026-12-25-prototype.md) put one letter in brackets instead, `!/tools/bi[n]/`, and got a name with an escaped wildcard wrong, such as `!/app/\[id\]/bin/`.
    - NoTrackedIgnoredFiles asks without these rules first, and with them only about the files it found. That is enough, because a dropped `!` rule can only make libgit2 ignore too much, and it is faster than the prototype's way, which skipped the rules that libgit2 surely keeps.
    - libgit2 also lets a `!` rule bring back a file whose folder is ignored, and Git does not. The rules in memory would have made this more frequent, so both checks also ask about the folders above a file (`IgnoredFolders`).
  - **Not covered,** as the spec says: rules in `.git/info/exclude` and in the global ignore file, and a `.gitignore` that is not in the index yet.
  - **Proof.** Snapshot tests of the example above for both checks, and of a nested `.gitignore` that brings a folder back. In a random test, git is the judge: random rules, from a fixed seed, must give the files that `git ls-files` lists. It takes a few seconds, and can run longer by hand.
  - **What it costs.** In ms, before and after, on 10,000 files, warmed up, on the machine of T11.1. The last row is a repository with the `.gitignore` of this one, which is mostly that of `dotnet new gitignore`; it was timed with a stopwatch, the median of 11 calls.

    | | `NoUntrackedFiles` | `NoTrackedIgnoredFiles` |
    |---|---|---|
    | No `!` rules | 125, 136 | 414, 445 |
    | `!` rules in 100 nested `.gitignore` files | 126, 185 | 421, 472 |
    | A `.gitignore` of about 400 lines, nothing dropped | 136, 223 | 2,060, 2,260 |

  - Once LibGit2Sharp ships a libgit2 with the fix, this code is deleted, and its tests stay.
- [ ] **T9.23 A repository inside the repository is not offered to `git add`.** The command offered today commits a link that nobody else can use, and then every check passes.
  - **What is wrong.** An agent can work in a worktree inside the repository, such as `.claude/worktrees/task1/`. When no rule ignores it, the Fix is `git add -- :/.claude/worktrees/task1/`. Git then stores a link to that repository and none of its files, `RunAll` is healthy, and whoever clones the repository gets an empty folder.
  - **What changes.** NoUntrackedFiles leaves such a folder out of the command, and a line of its own, with its whole path, says to add it to `.gitignore`. Git can tell exactly that it is a repository, so nothing is guessed. Spec first.
  - **Proof.** Snapshot tests: a nested repository alone, one next to a plain file, and a worktree, whose `.git` is a file and not a folder.
- [ ] **T9.24 Conflict markers left in a file are found.** Today a file with `<<<<<<<` in it can be committed, and every check passes.
  - **What is wrong.** A merge stops on a conflict, and git writes both versions into the file:

    ```text
    <<<<<<< HEAD
    the text on main
    =======
    the text on feature
    >>>>>>> feature
    ```

    An agent runs `git add` without editing the file. For git the conflict is now resolved, so NoConflicts passes, and the only Fix left is the command that continues the merge, which commits the file as it is. After a `git stash pop` there is not even that: `RunAll` is healthy right after `git add`.
  - **What changes.** NoConflicts also fails for a file that was in conflict and still has the markers. The message says to edit the file first and then to run `git add`. Spec first. The README says today that such a file passes, so it changes too.
    - The check reads only files that were in conflict. The index remembers them ([Resolve undo](https://git-scm.com/docs/index-format)), and LibGit2Sharp lists them in `Index.Conflicts.ResolvedConflicts`. A fresh clone, as on CI, has no such list, so the check works only where the merge was made.
    - The spec says what a marker is: the three kinds of marker line, at the start of a line. A heading underlined with `=======` alone is not one.
    - It is part of NoConflicts and not a check of its own, because such a conflict is not resolved.
  - **Proof.** Snapshot tests with real Git: markers left in and staged; resolved properly and staged; and a file that holds the markers but was never in conflict, which stays healthy.
- [x] **T9.25 The `--continue` command does not wait for an editor (together with T9.9).** An agent that pastes the command no longer hangs.
  - **What was wrong.** `git merge --continue` and `git rebase --continue` open an editor for the commit message. An agent has no terminal to close it in, and waited there until its timeout.
  - **What changed.** The command names `true` as the editor, a program that does nothing and ends at once, so git keeps the message it has prepared:

    ```text
    git -c core.editor=true merge --continue
    ```

    `git cherry-pick --continue` and `git revert --continue` open an editor only when git runs in a terminal. They get the same, because some agents run git in one. The command works from Git Bash, cmd, Windows PowerShell and PowerShell 7.
  - **Left as it is,** as the spec says:
    - The editor stays off for every step that this command goes through. When an interactive rebase still has a `reword` or `squash` step to come, that step keeps the prepared message, and git says nothing about it.
    - An editor named in the variable `GIT_EDITOR` still opens, because git asks that variable first. Some agents set it to `true` themselves.
  - **Proof.** `OfferedCommandsTests` stops a merge, a rebase, a cherry-pick and a revert with real Git, resolves the conflict, and runs the command as printed in a repository whose own editor fails. The last commit then has the message that git had prepared. With the old command the merge and the rebase fail there. The other two pass with it too, because a test has no terminal.
- [x] **T9.30 Sweep.** The checks that are too slow or too wide for a single task were run once, over all the code written so far: a Release build, `dotnet format`, JetBrains' inspections, a Codex review, a search for things that later tasks had left behind, and Stryker.NET. That tool changes the code in small ways (mutants) and looks whether a test notices.
  - **Fixed.** A version of YamlDotNet with a known vulnerability (18.1.0). Two settings in `.editorconfig` that contradicted the code, the final newline and the indentation of a block under a `case`, so `dotnet format --verify-no-changes` passes now. `FailureEntry.Rename`, which nothing called. Three findings of the inspections in tests. Six mutants that no test noticed: five have tests now, and one was in the code of `Rename`.
  - **Left.** Eight mutants. Two are in the general message for `git am`, which T13.6 replaces with tests of its own. The others are not worth a test, or cannot have a reliable one: `/dev/null`, which only a run outside Windows uses; the 5 s timeout of the version check, which would make a slow test; the cleanup when the process exits; and a timeout and a cancellation at the same instant, which the tests notice in some runs only.
- [ ] **T9.26 The README names the Git features that libgit2 reads wrongly, or not at all (with T9.13).** Today a user of such a feature gets a wrong answer or an unclear error, and nothing says why.
  - **What is wrong.** Some features give a wrong answer:

    | Feature | What the checks say today |
    |---|---|
    | Sparse checkout, which puts only some folders on disk | Every other file is `deleted`, and the Fix fails. |
    | A submodule with changes inside | It is `modified`, and the Fix never clears it. |
    | A filter such as Git LFS (tried with a plain filter), or a `working-tree-encoding` such as UTF-16; on Windows also a pattern in `.gitattributes` in another letter case than the file | A file that was saved without a change is `modified`, until `git add` or the next `git status`. |
    | Linux: a symbolic link to a folder that only a rule ending in a slash matches | Nothing, although `git status` shows the link. |

    Others give an error. T13.16 lists them.
  - **What changes.** The README lists all of these features, and the commands that turn a feature off where there are any. The library does not look for the features that give a wrong answer.
  - **Proof.** Each command in the list is run once, and the checks read the repository after it.
- [ ] **T9.32 A cherry-pick or a revert of several commits that was left half done is found.** Today every check passes, although some of the commits were never applied.
  - **What is wrong.** `git cherry-pick A B` stops on a conflict in A. An agent resolves it and runs `git commit`, where `git cherry-pick --continue` was needed. Now A is applied, and B never is. `git status` says "Cherry-pick currently in progress.", but libgit2 reports no operation, so `RunAll` passes. The same happens with `git revert A B`, and after a `git reset --hard` in the middle (git 2.56.0 and 2.34.1).
  - **What changes.** When libgit2 reports no operation, NoOperationInProgress looks for `sequencer/todo` in the repository's own Git folder. Git keeps its list of commits there until the last one is applied. The first word in it, `pick` or `revert`, names the operation, and the message is the one of T6.1: the command that it offers ends this state too, and so does aborting. Spec first.
  - **Proof.** Scripts with real Git, made like `Cherry_pick_sequence_conflict` and `Revert_sequence_conflict`, with the conflict resolved by `git add` and `git commit`. One more, finished with `--continue`, is healthy.
- [ ] **T9.33 The advice for a submodule does not undo a colleague's update.** Today the offered command can put the old version of a submodule back, and after it every check passes.
  - **What is wrong.** A submodule is another repository inside this one, and this one records which commit of it to use. A colleague moves the submodule `lib` to a newer commit. You run `git pull`, but not `git submodule update`, so the files in `lib` are still those of the old commit. The message says:

    ```text
    NoUnstagedChanges: 1 file has unstaged changes.
      modified: lib
    Fix:
      git add -- :/lib
    ```

    This command records the old commit again, and the next commit undoes the colleague's update.
  - **What changes.** When a submodule is not at the commit that is recorded, the message offers both ways out, because the check cannot know which one is meant: `git submodule update -- :/lib` goes to the recorded commit, and `git add -- :/lib` records the one that is there now. Both work in every folder. LibGit2Sharp tells this state (`SubmoduleStatus.WorkDirModified`) from a submodule with changed files inside, which stays as it is (T9.26). Spec first.
  - **Proof.** A test with real Git: the message for a submodule that is one commit behind offers both commands, and after the first one every check passes.
- [x] **T9.34 Sweep.** The same checks as in T9.30, over the code written since, but without a Codex review: a Release build, `dotnet format`, JetBrains' inspections, a search for things that later tasks had left behind, and Stryker.NET 5.2.0.
  - **Fixed.**
    - Both checks that walk the disk listed the tracked paths again each time they needed them. Now they do it once.
    - Six mutants that no test noticed: each makes a test fail now. With one of them, a file deleted from a folder that a `!` rule brings back failed NoTrackedIgnoredFiles with "0 tracked paths match ignore rules.".
    - Five findings of the inspections in the benchmarks were wrong, because BenchmarkDotNet needs its classes unsealed and its `[Params]` settable. Both inspections are off for that folder.
    - The spec and five open tasks still described the library before T11.4, and four test headers spoke of two commands where the message has one since T7.7.
  - **Stryker's score cannot be trusted here.** It said 100%. Its test runner, a preview, waits for the explicit tests (T9.22, T11.2), which never report a result, and counts each mutant that only they reach as noticed. It also counted mutants that change nothing, probably because one failed search for git makes every later test that runs git fail in the same process. So the mutants that only such tests noticed were checked again, most of them by hand and the others by reading the code. The next sweep needs the same care, or a run without the explicit tests.
  - **Left.** The mutants that T9.30 left, for the same reasons, and three kinds more:
    - A few that change nothing a test could see, such as `ConfigureAwait(true)`.
    - `GIT_EXEC_PATH`, which the search for git takes out of the environment. A test would have to set it for the whole test process, where other tests run git at the same time.
    - The code for a system without Git for Windows' launcher, which only a run outside Windows reaches. A test covers it there.
- [x] **T9.35 `RunAll` fails when a path that must stay ignored is not ignored any more.** An owner names `secrets/` once, and an agent that removes its rule from `.gitignore` cannot get a green run.
  - **What was wrong.** With `secrets/` in `.gitignore`, an agent removes that line. NoUntrackedFiles fails, but offers `git add -- secrets/key.txt`, and after that command every check passes. On CI, where the folder does not exist, every check passes at once.
  - **What changed.** A new option lists the paths, and when it lists any, one more check runs before the others:

    ```csharp
    git.RunAll(new RunAllOptions { MustBeIgnored = ["secrets/", ".env"] });
    ```

    - The check asks whether Git ignores each path, and does not look for the edit. So it also finds a `!` rule that brings the path back, goes on failing after the edit is committed, and accepts a rule written in another way.
    - The owner names the paths, so nothing is guessed (T9.8). That is also why the option is not called `Secrets`: the library does not know what is in the files.
    - For a folder it asks about a made-up file in it. For the folder itself, git and libgit2 disagree when the rules are `secrets/*` and `!secrets/readme.md`.
    - Its message comes first and says not to add the files, because the one of NoUntrackedFiles below it still offers `git add`.
  - **Left as it is.** The library only reads, so it cannot stop the edit. An agent can also take the path out of the option. That is a second edit, in a test, and no message suggests it.
  - **Proof.** Snapshot tests of the rule in place, removed, and undone by a `!` rule, with the folder on disk, not on disk, and committed.
- [x] **T9.36 The result of `RunAll` says how many files Git tracks and how long the run took.** A test can then log every run, healthy ones too, and show that the checks really looked at the repository.
  - **What is wrong.** A healthy result says only "All Git checks passed.". An agent fixes what a check finds before a person looks, so its owner sees only healthy runs, and cannot tell from them how large the repository was or what the checks cost. A test can time the call itself, but the number of files is known only inside the library.
  - **What changed.** `RunAllResult` has two more properties:

    ```csharp
    RunAllResult all = git.RunAll();
    output.WriteLine($"{all.TrackedFileCount} files, {all.Duration.TotalMilliseconds:F0} ms. {all.Message}");
    ```

    - `TrackedFileCount` is an `int`, the number of paths in the index. A conflicted file has up to three entries there and counts once. It is not called "files checked", because each check looks at a different set: untracked files are not in the number, and a skipped check does not change it.
    - `Duration` is a `TimeSpan`, the time of the whole call, with opening and closing the repository.
    - `Message` stays as it is. It is the text of a failure, and a time in it would make every run differ.
    - A `CheckResult` has neither. In `RunAll` the checks share work, so the first one that needs it would seem slow.
    - The library still writes no log. The test decides where the numbers go.
    - Spec first (Public API), and the README.
  - **Proof.** Value tests: the count with an untracked file next to the tracked ones, with a conflicted file, with no commits, and with every check skipped; and a duration above zero. The snapshots leave both properties out, because the healthy ones are shared by repositories of different sizes and a time is never the same twice. No verified file changes.
- [x] **T9.37 Sweep.** The same checks as in T9.30, over the code written since T9.34, without a Codex review: a Release build, `dotnet format`, JetBrains' inspections, a search for things that later tasks had left behind, and Stryker.NET 5.2.0.
  - **Fixed.**
    - An unused `using` in `NoTrackedIgnoredFilesCheck`.
    - Three sentences that stopped holding when `MustBeIgnored` arrived: the spec counted at most five check messages in a `RunAll` message and said that every check has a `GitCheck` member, and the README said the same.
    - No test put a rule that libgit2 throws away into the `.gitignore` of a subfolder, so a rule given back in the wrong folder went unnoticed. A new script does.
    - No test showed that names differ by case when `core.ignorecase` is not set.
  - **Stryker.** 98.4% on the library and 98.7% on `GitAssertions.Testing`, before the new tests and comments. It ran on a copy of the repository without the explicit tests, which its test runner waits for and never gets a result from.
  - **Mutants.** Each one that survived is now silenced by a `// Stryker disable` comment that says why, except two that a test catches: a new test for `core.ignorecase`, and a new script that stops `git am` on a conflict, which no test did before.
- [ ] **T9.38 A file that was replaced by a link is reported.** Today `git status` shows a change, and `RunAll` is healthy.
  - **What is wrong.** A tracked file is replaced by a symbolic link of the same name. `git status` calls that a `typechange` (` T readme.txt` in the short form). libgit2 reports it as `TypeChangeInWorkdir`, which NoUnstagedChanges does not look at, so the check passes.
  - **What changes.** The check lists the file with a kind of its own, `typechange`, and the same Fix lines as `modified`. Spec first.
  - **Proof.** A snapshot test. It is skipped where `File.CreateSymbolicLink` is refused, as on Windows without Developer Mode.
- [x] **T9.39 The offered commands work in every folder.** A person or an agent can paste them into a terminal that is open in any folder of the repository, not only in its root.
  - **What an offered command is.** When a check fails in a test, its message has a `Fix:` section with a command such as `git add -- src/a.cs`. Neither the library nor the test runs it. The person or the agent who reads the message may paste it into a terminal, and the library cannot know which one: Git Bash, cmd or PowerShell, open in any folder.
  - **What was wrong.** The paths in a command started at the root of the repository. Pasted into a terminal in the subfolder `src`, the command failed, and nothing said why:

    ```text
    git add -- src/a.cs
    fatal: pathspec 'src/a.cs' did not match any files
    ```

  - **What changed.** The path is written as `:/src/a.cs`, which git reads from the root in every folder ([pathspec](https://git-scm.com/docs/gitglossary)).
    - It works in `git add` from Git Bash, cmd and PowerShell, and in `git rm --cached`, `git restore` and `git check-ignore`.
    - A path that begins with `-`, `_`, `,`, `=` or `@` is written with a second colon, `:/:_config.yml`. Without it git takes the character for more magic and stops: `fatal: Unimplemented pathspec magic '_' in ':/_config.yml'`.
    - `git mv` does not take it (`fatal: bad source`), so the `git mv` commands of T12.2 and T12.6 still work only in the root.
  - **Proof.** `OfferedCommandsTests` runs the command of each kind, for untracked, unstaged and ignored files, with real Git in a subfolder, on names that begin with a letter, a digit, and each punctuation character a command takes. Git then has nothing left to list.
- [ ] **T9.40 The checks give git's answer on real repositories.** A test runs them on about 20 public repositories and lets git judge, which finds the cases that nobody thought of.
  - **What is wrong.** Our tests build small repositories, each around a case that someone knew. The [review](review-2026-12-25.md) ran the checks on 12 popular repositories by hand, and that is how T9.21 and T9.22 were found. Since then T9.22, T11.4 and T11.5 changed how the checks read the ignore rules and the disk, and nothing has repeated that run.
  - **What it needs first.** T9.21, T9.38, T9.39, T12.2 and T12.6, because each changes what a check says about an ordinary clone, and T9.49, which keeps every run. T9.23, T9.24 and T9.32 can wait: a clone has no worktree inside it and no merge that stopped, so this test cannot reach them.
  - **What changes.** An explicit test, `RealRepositoriesManualTests`, with one row for each repository and a category of its own, `RealRepositories`. It runs by hand and never on CI, because it downloads a lot. The README (Build) says how to run it.
    - **The list** names each repository by its URL and a full commit SHA, so a second run reads the same files, and says why it is there. BenchmarkDotNet, EF Core, Polly and Serilog are in it, because the review found something in each. The others are chosen until the list has all of these: `!` rules in nested `.gitignore` files, tracked files that a rule matches, `.gitattributes` with line endings, submodules, symbolic links, names outside ASCII, a folder spelled in two ways, more than 50,000 files, and a few repositories that are not .NET.
    - **The download** is one commit without its history, `git fetch --depth 1 <url> <sha>`. It stays in a folder that whoever runs the test names, on a drive with enough room, so a second run needs no network. The temp folder may be on a small drive. Each row starts with `git reset --hard` and `git clean -ffdx` there. Nothing in a repository is built or run.
    - **The settings** are the same on every machine, because the tests hide the user's own. On Windows the clone gets `core.autocrlf=true`, which most people there have, and `core.longpaths=true`.
    - **Each row compares three states** with git, each check by itself and in `RunAll`:
      1. the fresh clone;
      2. after about 50 random changes from a fixed seed: files edited, deleted, renamed, replaced by a link, and added, some of them in ignored folders and in folders that a `!` rule brings back. Many of the new paths are made from the ignore rules of the repository itself. The changes are chosen first, as a list, and then made, so that a part of the list can be made again;
      3. after every command that the messages offer was run as printed, from a subfolder. The check that offered it must then pass.
    - **Git's answer** comes from these commands:

      | Check | Git |
      |---|---|
      | NoUntrackedFiles | `git ls-files -z -o --exclude-standard` |
      | NoTrackedIgnoredFiles | `git ls-files -z -i -c --exclude-standard` |
      | NoUnstagedChanges | the second column of `git status --porcelain -z`, without `??` |
      | NoConflicts, NoOperationInProgress | healthy, because nothing was merged |

    - **Git has no answer** for NoNameClashes and for the check of T12.6. On a fresh clone the second one must be healthy. Whatever NoNameClashes finds is looked at once by a person, and then stands in the list as expected.
    - **A failing check is no failure of the test.** Many popular repositories track files that a rule matches. Only a different answer than git's is one. The features of T9.26 are known to differ, so the list names them for the repositories that use them, and any other difference fails.
    - The output has a line for each repository, with the number of files and the time of `RunAll` (T9.36), so a repository that is far too slow shows too.
    - **Two places keep what was found,** so that a person can review it later:
      - The log of `LoggedGitAssert` (T9.49) has what the library said: each failing check with all its files, the message, the commit and the time. Every fresh clone goes through it. A changed clone does only when the library and git differ: `RunAll` then runs once more, with the log, before the clone is reset. All repositories on the machine share this log, and hundreds of changed clones would bury the rest.
      - A report file of the test has what the log does not know. A line with the repository, the SHA and the seed is written before each run, so a run that takes the process down can be found and repeated. For each difference it has the path, both answers, the ignore rule that matches, and the changes that were made.
    - **A difference is made small** before a person looks at it. The test resets the clone and makes only the changes that touch the reported path or a `.gitignore`. While the difference stays, it halves that list. When it does not come back, the report keeps the full list. A library for random tests, such as FsCheck, would do this too, but it tries many more times, and each try on a large repository takes seconds.
  - **Done so far.** The test is there, with 21 repositories, the first two states, the log, the report and the reduced list of changes. Still missing, so this task stays open:
    - the third state, the offered commands, which T12.3 still changes;
    - a file replaced by a link, until T9.38 is done;
    - what NoNameClashes finds on a fresh clone is only in the report and the log, and is not compared with the list;
    - in the list, a repository with a folder spelled in two ways, and a check that it has all the other features named above.
  - **What a difference becomes.** A small scenario that shows it, as a script or a C# test, so CI guards it from then on. The fix is a task of its own, unless it is a line or two.
  - **Proof.** The test passes on Windows and on WSL, and this task then has the number of repositories, the differences found, and what became of each. And the test can fail: with the repair of T9.22 switched off, BenchmarkDotNet must turn red.
- [ ] **T9.41 Release 0.4.0 to the local folder feed.** The projects that test the library get everything since 0.3.0, and new checks meet real work long before 1.0.
  - **Why before 1.0.** 0.3.0 has neither the repaired `!` rules (T9.22), nor the single walk over the disk (T11.4, T11.5), nor the options of `RunAll` (T12.1, T9.35). No other project has run them.
  - **What goes in first,** in this order. The release can be made after any step, and the rest then goes into 0.5.0:
    1. T9.9 with T9.25, done: a command that threw work away, and one that hung an agent.
    2. T9.21. T9.39 is done: it changed most verified files, so it came before the other messages.
    3. T9.38, T12.2, then T12.6. They make `RunAll` fail where it passed, so a false alarm has to show up now.
    4. T9.40, on the commit that is released.
    5. T9.24, T9.32 and T9.23. T9.40 cannot reach them, only daily work can.
  - **What changes.** As in T8.17: the release commit is tagged `v0.4.0` and packed with `dotnet pack src/GitAssertions -c Release -p:Version=0.4.0 -o <folder>`. GitAssertions.Testing is released with it (T11.9), and so is GitAssertions.Logging (T9.49), under the same version, 0.4.0.
  - **Proof.** A project that tests the library restores 0.4.0 from its `nuget-local/`, on a developer's machine and on CI, and its tests pass or fail for a reason that is true.
- [ ] **T9.42 The real repositories once more, just before 1.0 (after every other task before 1.0).** T9.40 then covers the code that is published.
  - **What changes.** The test of T9.40 runs twice: on the same commits as before, which shows what our changes did, and then on the newest commit of each repository, which brings files that the library has never seen. The new SHAs stay in the list.
  - **Proof.** Both runs pass on Windows and on WSL, and every difference found has its scenario, as in T9.40.
- [x] **T9.43 The tasks and the class comments give a newcomer the context.** Someone who opens one file, or one task, understands it without having seen the rest of the repository.
  - **What was wrong.** Whoever wrote a text knew the context and left it out. The comment on `CommandPath` once began like this:

    ```text
    How a path is written in a fix command [...]. A person or an agent may paste the command into bash, PowerShell or
    cmd, in any folder of the repository
    ```

    A reader who knows that the library runs in unit tests asks why anyone would paste anything. Nothing said that the command is text in the message of a failed test, that neither the library nor the test runs it, and that the reader of the message may run it in a terminal of their own.
  - **What changed.** Every task in this file, and the comment on every type in `src`, `tests` and `benchmarks`, was read as if it were the first text of this repository that the reader sees. Where it did not say what the thing is, who does what, or what a word means that is only used here, a sentence or two was added. A text that said all this stayed as it was: 62 of the 83 types did.
    - **The tasks** share one example of a message, above the table [Words used below](#words-used-below). The table got the words that were missing, such as "healthy", "entry" and "`!` rule".
    - **Two kinds of statement were wrong since T9.39,** and are corrected. The comment on `CheckResult.Message` still sent the reader to the root of the repository to run a command. Five open tasks (T9.21, T9.23, T9.33, T12.3, T12.7) showed today's commands without the `:/`. They were run again with it, with real Git.
  - **The rule for new texts.** "How a task is written" above, and `AGENTS.md` for comments, ask the same questions, so that the next text does not need the same repair.
  - **Proof.** Only comments changed in the code: the diffs show it, and the analyzer build and the tests pass.
- [x] **T9.44 Each class of the library has one responsibility.** Whoever changes one thing, such as how a path is printed, finds everything about it in one class, and nothing else there.
  - **What was wrong.** Classes grew a few lines with each task, and some ended up with a second subject. `GitAssert`, the public class, also opened the repository, translated the errors of LibGit2Sharp, and held the loop of `RunAll`. No review objected, because each saw only a few more lines in a class that was there already.
  - **What changed.** Six subjects have a class of their own. The code was moved, not rewritten: the public API and every message are the same.

    | Class | What it holds | Where it was |
    |---|---|---|
    | `PrintedPath` | How a path is shortened and escaped outside a command | `FailureMessage` |
    | `RunAllMessage` | The message of `RunAll` | `RunAllResult` |
    | `IntentToAdd` | How a file recorded with `git add -N` is recognized | `NoUnstagedChangesCheck` |
    | `UntrackedFiles` | Which files are untracked | `NoUntrackedFilesCheck` |
    | `RepositoryReader` | Opening the repository, and the errors of LibGit2Sharp | `GitAssert` |
    | `AllChecks` | Which checks `RunAll` runs, and in what order | `GitAssert` |

  - **Left whole.** `NoTrackedIgnoredFilesCheck` finds files and groups them by ignored folder. Both need the same `IgnoredFolders`, so two classes would only pass it around.
  - **The rule for new code.** The self-review in `AGENTS.md` asks of every class that a task added code to whether its responsibility grew.
  - **Proof.** All tests pass, and no test and no verified file changed.
- [x] **T9.45 `GitCli` has one responsibility.** Whoever changes how git is found, or the environment it runs in, finds it in one class.
  - **What was wrong.** `GitCli` had 470 lines and three subjects: running a command, finding git and checking its version, and the environment that cuts git off from the machine's config.
  - **What changed.** The last two have classes of their own, internal to `GitAssertions.Testing`: `GitProgram` and `GitEnvironment`. `GitCliTests` is split the same way. The code was moved, not rewritten, and the public API is the same.
  - **Proof.** The same tests pass, only in three classes.
- [x] **T9.46 The test helpers have one responsibility each.** Whoever adds an instruction to the script scenarios, or changes how a snapshot reads, has less to read first.
  - **What was wrong.** `GitScript` played a script, split its lines into words, and converted line breaks. `CheckResultSnapshot` called Verify and printed the results as text.
  - **What changed.** Three classes were split off: `ScriptLine` splits a line, `LineBreakConverter` converts line breaks, and `SnapshotText` prints a result. `GitAssertions.Architecture.Tests` compiles the snapshot helper too, so its project file links `SnapshotText`.
  - **Proof.** All tests pass, and no verified file changed.
- [x] **T9.47 The longest path of a message is one number in the code.** A path of up to 200 characters is printed whole and may go into a fix command. A longer one is shortened, and no command takes it.
  - **What was wrong.** The number was there twice, in `PrintedPath` and in `CommandPath`. Had someone lowered only the first to 150, a path of 180 characters would have been cut in the list of files and whole in the command below it.
  - **What changed.** `PrintedPath` takes the number from `CommandPath`. No message changes.
  - **Proof.** The tests pin both sides at 200 characters as before: `CommandPathTests` and `FailureMessageSafetyTests`.
- [x] **T9.48 Sweep.** The same checks as in T9.30, over the code written since T9.37, without a Codex review: a Release build, `dotnet format`, JetBrains' inspections, a search for things that later tasks had left behind, and Stryker.NET 5.2.0.
  - **Fixed.**
    - No test had a `.gitignore` in a folder with brackets in its name, such as `app/[id]/`, whose `!` rule libgit2 throws away. Now one does.
    - Two `// Stryker disable` comments stood in the middle of an expression, where `dotnet format` asks for a CRLF line break against `.editorconfig`. They stand in front of the statement now.
  - **Stryker.** It ran on the 24 library files changed since T9.37, not on everything. One mutant of 382 survived, in the code that handles such a folder name, and the new test catches it.
  - **Explicit tests.** Stryker's test runner handles them wrongly (T9.34), so they are in classes of their own whose names end in `ManualTests`, and a filter leaves those classes out. It no longer needs a copy of the repository.
  - **Responsibility.** No class took on a second one.
- [x] **T9.49 Every logged run can be looked at weeks later (before T9.40).** Whoever tests the library reads in one file what it said, how long it took and whether it crashed, for every repository on the machine, and notices what a single green test hides.
  - **What is wrong.** The result of `RunAll` is gone when the test ends. A run that took ten times as long as the day before, or one that threw once and passed on the next try, leaves nothing to look at. T9.36 gave the result its numbers, but each test has to write them down itself.
  - **What changes.** A third package, `GitAssertions.Logging`, with one class. It opens the repository, runs the checks, writes the log, and returns the same `RunAllResult`:

    ```csharp
    RunAllResult all = LoggedGitAssert.RunAll(repoPath);
    ```

    - **One log for each user**, whatever repository or test process writes to it: `GitAssertions/runs-<date>.log` in the user's local app data. There is a new file every day, and one is kept for 62 days. [Serilog](https://github.com/serilog/serilog-sinks-file) does that. Its own limit of 31 files is switched off, or a month would be all there is.
    - **Two entries for each run**, `started` and `finished`, with the same `RunId`. A crash in libgit2, which is native code, ends the whole process, and no `catch` runs. Then `started` stands alone. So it does after a hang, or when someone stops the tests.
    - **An exception** gives a `failed` entry instead of `finished`, and still reaches the test.
    - **What an entry holds:** the repository, the branch, the report, the files of each failing check, the time, the memory, the number of tracked files, and the version of the library, without which two runs a month apart cannot be compared.
    - **The memory** is what the run allocated on its own thread (`GC.GetAllocatedBytesForCurrentThread`). The other methods of `GC` count the whole process: with four other runs beside it, the same run read as 543 KB with this one, and as anything from 2,603 to 3,511 KB with `GC.GetTotalAllocatedBytes`. None of them sees the memory of libgit2.
    - **Indented JSON**, with the report as a list of lines, so a person can read it as it is.
    - **A log that cannot be written fails no test.**
  - **Why a package of its own.** The library stays without a log and without Serilog, for everyone who wants neither.
  - **Why not a method that takes the result,** such as `Logged(git.RunAll())`. C# runs `RunAll` before it enters that method. So an exception never gets there, and neither does the time or the memory before the run.
  - **Who uses it here.** `ThisRepositoryTests` for its `RunAll`, and T9.40 for each of its repositories. The other tests do not: they break small repositories on purpose, hundreds in each run, and would bury everything else.
  - **Proof.** Four value tests, each with a log folder of its own: a failing run, one that throws, a log that cannot be written, and many runs at once in one file. They stay few, and Stryker.NET does not run on the package: a mistake in it costs a log entry, never a wrong answer about a repository. And after a run of the test suite, the log of the machine has the two entries of `ThisRepositoryTests`.
- [ ] **T9.50 `MustBeIgnored` understands a path with backslashes (Windows).** An owner who writes `secrets\key.txt`, or builds the path with `Path.Combine`, is no longer told that an ignored file is not ignored.
  - **What is wrong.** `.gitignore` holds `secrets/`, and a test on Windows lists the file with a backslash:

    ```csharp
    git.RunAll(new RunAllOptions { MustBeIgnored = [@"secrets\key.txt"] });
    ```

    ```text
    MustBeIgnored: 1 path is not ignored.
      secrets\\key.txt
    Fix: ignore them again in .gitignore. Either a rule is missing there, or a ! rule brings them back.
    ```

    The rule is there, and `git check-ignore "secrets\key.txt"` on Windows finds it. libgit2 takes the backslash for a letter of the name, so it sees one file in the root. The message sends the reader to `.gitignore`, where nothing is wrong.
  - **What changes.** Spec first.
    - On Windows, a backslash in a path of the option is read as a slash, as Git does there. No file name on Windows can hold a backslash, so nothing else can be meant. `secrets\` is then the folder `secrets/`.
    - The result and the message show the path with slashes, like every other path. The spec says today that they show it as written in the option.
    - On Linux and macOS nothing changes. A name can hold a backslash there, and Git reads it so.
  - **Why no exception.** `Path.Combine("secrets", "key.txt")` gives a slash on Linux and a backslash on Windows. An exception would break a test on Windows that is right on Linux.
  - **Left as it is.** An absolute path still fails as not ignored. The option takes paths relative to the root, and its comment says so.
  - **Proof.** Snapshot tests: on Windows, `secrets\key.txt` and `secrets\` with the rule in place are healthy, and `secrets\key.txt` without the rule fails and prints `secrets/key.txt`. On Linux, `secrets\key.txt` fails under the rule `secrets/`.
- [ ] **T9.51 One class runs the steps that make libgit2 read ignore rules as Git does, `CorrectedIgnoreRules`.** Whoever writes the next check that asks about ignored files cannot leave out a step.
  - **What is wrong.** libgit2 drops some `!` rules (T9.22), so the question whether Git ignores a path takes three steps, in this order:

    ```csharp
    contents.DroppedIgnoreRules.GiveBack(repository);        // 1. add the dropped rules, in memory
    var ignoredFolders = new IgnoredFolders(repository);     // 2. ask
    repository.Ignore.ResetAllTemporaryRules();              // 3. remove them again
    ```

    - Without the first, libgit2 ignores too much. Without the third, the next check sees rules that beat every `.gitignore`.
    - No class is responsible for the steps. The first two are repeated in `MustBeIgnoredCheck`, `NoTrackedIgnoredFilesCheck` and `UntrackedFiles`, and the third is in `AllChecks` and `UntrackedFiles`.
    - All of them do it right today, so no answer is wrong. But nothing tells the author of a fourth place about the steps, and the compiler accepts code that leaves one out.
  - **What changes.** A new internal class, `CorrectedIgnoreRules`, has this one responsibility. Creating it does the first step, it answers the question, and disposing it does the third:

    ```csharp
    using var rules = CorrectedIgnoreRules.AsGitReadsThem(repository, trackedPaths);
    ```

    - Its comment names the three steps, says that each is obligatory and in this order, and what goes wrong without it.
    - It only runs the steps. `DroppedIgnoreRules` still finds the rules to add, and `IgnoredFolders` still answers for a path and the folders above it.
    - The three classes use it, and `AllChecks` no longer resets anything.
    - NoTrackedIgnoredFiles also asks libgit2 once before the rules are added, because that is faster. That question stays as it is, with a comment that says why it skips the steps.
  - **Proof.** All tests pass, and no verified file changes. The script scenario `Nested_repository_and_new_ignore_file` fails when the third step is missing. The explicit test that compares random rule sets with real Git (`RandomIgnoreRulesManualTests`) passes.
- [x] **T9.52 An ignore rule that ends in a backslash or a tab is read as Git reads it.** A key file that Git does not ignore no longer passes the checks because of a typing mistake in `.gitignore`.
  - **What is wrong.** Someone on Windows writes `secrets\` instead of `secrets/`. To Git, a rule with a backslash at its end never matches, so `git status` shows `?? secrets/key.txt`. libgit2 reads the rule differently, and how depends on what follows the backslash:

    | `.gitignore` | Git | The library |
    |---|---|---|
    | `secrets\` with a CRLF line break, or as the last line without a line break; `secrets\/` | ignores nothing | takes `secrets/` for ignored: NoUntrackedFiles does not report the key, and `MustBeIgnored` accepts `secrets/` |
    | `secrets/` and a tab, a vertical tab or a form feed | ignores nothing | the same |
    | `secrets\` with an LF line break, and `logs/` on the next line | ignores `logs/` only | loses the rule `logs/` |

    In the last case the message offers to add a file that Git ignores:

    ```text
    NoUntrackedFiles: 2 untracked files found.
      logs/app.log
      secrets/key.txt
    Fix:
      git add -- :/logs/app.log :/secrets/key.txt
    ```

    NoTrackedIgnoredFiles is wrong in the same way, and a `!` rule that ends so is misread too. With `secrets/*`, and then `!secrets/**` and a vertical tab, Git still ignores the folder. The library takes it back, so it offers to add `secrets/key.txt`, and does not report a tracked file in `secrets/`. The test on real repositories (T9.40) found this in Polly, after one of its random changes had put a vertical tab at the end of `!eng/**`.
  - **What changes.** Spec first: "Ignore rules" gets this as a third difference between libgit2 and Git. When a tracked `.gitignore` holds such a rule, `DroppedIgnoreRules` adds rules in memory:
    - First a `!` rule for each path that libgit2 takes for ignored by mistake. Then every other rule of every `.gitignore`, in Git's order, and not only those from the first `!` rule on. The broken rule itself is never added, because in memory it would swallow the next one.
    - Two shortcuts rely on libgit2 ignoring too much and never too little, which is not true here: the first walk in `WorkingTreeWalk`, and the first question in `NoTrackedIgnoredFilesCheck`. Both are skipped then. A repository without such a rule keeps them, and its speed.
    - `secrets\\`, where the first backslash makes the second one plain, and a backslash before a space at the end are valid rules, and stay as they are.
  - **Left as it is.** Such a rule in `.git/info/exclude`, in the file `core.excludesFile` names, or in a `.gitignore` that is not in the index yet is still misread, as with the dropped `!` rules. And when one of those two files has the same rule typed right, the path reads as not ignored, because the `!` rule in memory beats them too.
  - **Proof.** A script scenario for each row of the table, one for the `!` rule with a vertical tab, and snapshot tests of `MustBeIgnored` for the same rules. `MistypedIgnoreRulesManualTests` passes, and has no `Pending` trait any more.
- [ ] **T9.53 The random test of ignore rules covers broken rules and `MustBeIgnored` (after T9.52).** The tests catch it when the library and Git read a mistyped rule differently, or when `MustBeIgnored` gives another answer than Git.
  - **What is wrong.** `RandomIgnoreRulesTests` writes random `.gitignore` files and compares the checks with real Git. It did not find the error of T9.52, for two reasons: it never writes a rule that ends in a backslash or a tab, and it compares only NoUntrackedFiles and NoTrackedIgnoredFiles.
  - **What changes.**
    - A plain run tries rules with a typing error too, such as `\`, `\/` or a tab at the end. Only `MistypedIgnoreRulesManualTests` tries them so far, by hand. Some files have no line break at the end.
    - `RandomIgnoreRulesComparison` also lists the paths of its tree in `MustBeIgnored`, and compares the result with `git check-ignore --no-index`. For a folder it asks git about a made-up file in it, as the check does.
    - The spec and the README, which describe the test, say so.
  - **Why no fuzzing tool,** such as SharpFuzz. It finds inputs that crash the code. The errors here are wrong answers, which only a comparison with Git shows.
  - **Proof.** The test fails without the change of T9.52 and passes with it, and so does the long run by hand, `RandomIgnoreRulesManualTests`.
- [ ] **T9.54 A new file in the root is found when a rule ignores every folder.** Today NoUntrackedFiles passes although `git status` lists the file, so it can be forgotten in a commit.
  - **What is wrong.** Someone wants Git to ignore every folder but one, and writes this into the `.gitignore` in the root:

    ```text
    */
    !src/
    ```

    A rule with a slash at its end is about folders only, so a new file `new.txt` in the root is not ignored. Git and the library then differ:

    | | Answer |
    |---|---|
    | `git status --porcelain` | `?? new.txt` |
    | The library | `NoUntrackedFiles: OK.` |

    libgit2 takes the root itself for a folder that `*/` ignores, and with it every file directly in it. The same happens with `**/`, `/*/` and `/**/`. Files in subfolders are reported correctly, and so are tracked files that a rule ignores.
  - **What changes.** Spec first: "Ignore rules" gets this as one more difference between libgit2 and Git. When the root `.gitignore` holds such a rule, the library asks libgit2 by path about each file directly in the root that the walk left out. Asked by path, libgit2 does not match a folder rule with a file in the root. This is read from its code and not tried out yet. A repository without such a rule keeps its speed.
  - **Proof.** A script scenario for `*/` with `!src/`, and snapshot tests for the other three forms. `IgnoreRuleSetGenerator` leaves such rules out today (`IgnoresEveryFolder`). That exception goes, and `UntrackedFilesManualTests` still passes. The tree of the random tests, `IgnoreRulesTree`, gets an untracked file in the root. `RandomIgnoreRulesTests` then fails without the change and passes with it, because its rules hold such a rule already.
- [ ] **T9.55 The random tests of ignore rules try more kinds of names and files (after T9.52, T9.53 and T9.54).** They can then find a difference from Git that needs a name, a file or a mix of rules that they never write today.
  - **What is wrong.** The random tests write rules into the `.gitignore` files of one small repository, the `IgnoreRulesTree`, and compare the checks with Git, or a fast way with a slow one. The rules change with each try, but always speak about the same 14 folders and three file names. More time then brings little: a full minute of `UntrackedFilesManualTests`, 6,023 sets of rules, found nothing that its usual 4 seconds had not.

    A gap in the tree also hides errors. The tests with Git as the judge write a rule such as `*/` into the root file in 2 of the 40 sets of a plain run, and in 78 of the 2,000 of the long run. They never found T9.54, because no untracked file lies in the root of the tree. With one there, the rule `*/` alone is enough to fail.
  - **What changes.** Only test code.
    - **More in the tree.** It stays one fixed tree, written once:

      | New | Example | Why |
      |---|---|---|
      | A tracked and an untracked file in every folder; seven of the 14 have no untracked one today | `tools/new.txt` | An error shows only where a file is there to be missed. The root gets its file in T9.54 |
      | A file with the name of a folder elsewhere | the file `src/build` beside the folder `build/` | libgit2 has code of its own for a folder rule that meets such a file |
      | A name that starts with another name | `src/bin2/`, `src-gen/` | A rule for `src/bin/` must not reach it |
      | A name that needs a backslash in a rule | `#notes/`, `!keep/` | Without one, the line is a comment or a `!` rule |
      | A space in a name, or at its start | `my dir/`, ` lead/` | Only a space at the end of a rule is left out |
      | A letter outside ASCII | `ł/`, `é/`, with rules for `Ł/` and `É/` | Git ignores case for ASCII letters only |
      | A name that starts with a dot | `.env`, `.vs/` | `.*` matches it, and `.gitignore` too |
      | A `.gitignore` that is tracked but deleted from disk, and one four folders deep | `src/deep/one/two/.gitignore` | The order of the files decides which rule wins |

    - **More in the rules.** `IgnoreRuleSetGenerator` also writes ranges such as `[a-c]in/` and `[!a]in/`, comments, empty lines, and a byte order mark at the start of a file. Some sets have rules in `.git/info/exclude` too, which a `!` rule in a `.gitignore` takes back.
    - **One long run, by hand.** `MistypedIgnoreRulesManualTests` searches for a minute, or for as long as `-e CsCheck_Time=600` says, and its timeout leaves room for ten minutes. A minute was about 630 sets of rules with the tree of today. The README has the command. The run keeps the machine busy, so an agent asks before it starts one.
    - **One difference hides the next.** CsCheck reports only the smallest set that fails. So each difference found is left out of the generator, with a "Known defect" comment, before the run goes on. The fix takes the exception out again.
  - **Why no random tree.** Whether Git ignores a path depends on the rules, the path and the folders above it, and not on the files beside it. So one tree with more names tries as much as many small ones. It needs no `git add` for each try, and a failure prints only the rules.
  - **What to expect.** 32 single cases of the names and rules above were tried by hand on Windows, and the checks gave Git's answer for each. What is new is their mix, with `!` rules and with each other.
  - **Left as it is.**
    - `RandomIgnoreRules` keeps writing its own rules, from a fixed seed. Its test tries the same rules in every run, so when it turns red, the last change is the cause. It gets the new names, because it cuts its rules from the same tree.
    - Known differences stay out: `!` rules and typing errors in `.git/info/exclude`, a `.gitignore` that is not in the index, and one folder spelled in two ways (T13.18). So do names that Windows cannot hold, such as `a*b`, so that a seed gives the same rules on every system.
    - Links, submodules and repositories inside the repository have tasks of their own (T9.23, T9.38, T13.17).
  - **Proof.**
    - For each new kind of name and rule, an error is planted in the library that only this kind can show, and a random test turns red.
    - The long run ends without a difference on Windows and on WSL. Each difference found on the way has a script scenario or a C# test, and a task of its own unless the fix is a line or two.
    - A plain run takes no longer than before, and `UntrackedFilesManualTests` still searches for 4 seconds.
- [x] **T9.56 Sweep.** The same checks as in T9.48, over the code written since then, without a Codex review: a Release build, `dotnet format`, JetBrains' inspections, a search for things that later tasks had left behind, and Stryker.NET 5.2.0.
  - **Fixed.**
    - The documentation of `RunAllResult.Results` left out NoNameClashes, and the specification did not say that the line with the folders of a limited run counts toward the limit of the `RunAll` message.
    - `SplitIgnoreRule` returned early for a rule with no name in it, such as `//`. The code after it gives the same answer, so the early return is gone.
    - The inspections gave 29 warnings, none of them about a bug. The code is clearer now, or a comment says why it is right.
  - **Stryker.** It ran on the 42 library files changed since T9.48. Of 866 mutants 5 survived, and 11 were in code that no test ran. New tests catch 13 of the 16, one went with the early return, and one with a `break` in `TrackedNames.HaveClash` that only saved time and is a `return` with the answer now. The last has a `// Stryker disable` comment with the reason.
  - **Property tests run by hand.** They try other input in every run, so a plain run could fail on a change that has nothing to do with it. They are explicit now, in classes whose names end in `ManualTests`, and the README has the command. Stryker leaves those classes out. One mutant had only a property test recorded as catching it, and a plain test catches it now.
  - **A property test that failed for no reason.** `PossibleIgnoreRulesTests` said once that the rule `/bin/` ignores `src/bin/a.txt`. The test kept one repository open while it wrote one set of rules after the other, and libgit2 can keep the old rules when a `.gitignore` gets new ones of the same length right after. In a trial an open repository gave the old answer 123 times of 200, and one opened after the change never did. Three of the property tests kept one open, and now open it again for each set. The library opens the repository for each call, so it is not affected.
  - **Responsibility.** No class took on a second one.
- [ ] **T9.57 A tracked file whose place a folder took is found when a rule ignores that folder.** Today NoTrackedIgnoredFiles passes where Git says that a rule matches the file.
  - **What is wrong.** A repository tracks a script called `build`, and its `.gitignore` has the rule `build/`. A rule with a slash at its end is about folders only, so the script is not ignored. Then someone deletes the script, and the next build writes its output into a new folder `build/`. Now the rule matches the tracked path too, because Git looks at what is on disk:

    | | Answer |
    |---|---|
    | `git ls-files -i -c --exclude-standard` | `build` |
    | Version 0.3.0 of the library | NoTrackedIgnoredFiles fails and names `build` |
    | The library today | `NoTrackedIgnoredFiles: OK.` |

    - `PossibleIgnoreRules`, which came with T11.12, picks the tracked files that libgit2 is asked about. It goes by the index, where `build` is still a file, so libgit2 is never asked.
    - `RunAll` fails all the same, because NoUnstagedChanges reports `build` as deleted. The answer is wrong for whoever calls NoTrackedIgnoredFiles by itself, or skips NoUnstagedChanges.
    - The test on real repositories (T9.40) found this in NUnit, after one of its random changes had put a folder in the place of `TestResult.cs`, which the rule `[Tt]est[Rr]esult*/` matches.
  - **What changes.** Spec first: "Which tracked files a rule may ignore" gets this case. `PossibleIgnoreRules` says yes to a tracked file when a rule may ignore its path as a file or as a folder. A yes is only a question to libgit2, which looks at the disk and gave Git's answer in 0.3.0. The class itself still reads no file but the ignore files. A healthy repository keeps its speed: only a file with the name of an ignored folder, such as the script `build`, costs one more question, about 0.15 ms.
  - **Proof.** A snapshot test in `NoTrackedIgnoredFilesTests`. The tree of the random tests, `IgnoreRulesTree`, gets a tracked file that is a folder on disk, so that Git judges the case under many rules, and `RandomIgnoreRulesTests` has to fail without the change. The test of T9.40 finds no such difference any more without the exception for it, `KnownDifference`, which is deleted.
- [x] **T9.58 The random changes of the test on real repositories aim at the ignore rules.** The test then finds in most runs what it found by luck before, and has a chance to find what nobody knows yet.
  - **What was wrong.** The test of T9.40 makes about 50 random changes in a clone and compares the checks with Git. It had found two mistakes of the library, T9.52 and T9.57, and both by luck:
    - The changed files were chosen evenly, and a large repository has up to 58,000. So a `.gitignore`, or a file with the name of a rule, was hardly ever one of them. T9.57 showed in 1 of 147 changed clones.
    - Nothing changed an ignore rule on purpose. T9.52 showed because "change the last byte of a file" happened to hit a `.gitignore`, and made a vertical tab of its last line break.
    - No file was changed twice, so none was staged and then edited again.
  - **What changed.** Only test code.
    - **Files:** half of the tracked files that are changed have the name of a rule, or are a `.gitignore`. Git finds them: it gets every rule without its `!` and without the slash at its end, and lists the tracked files that match.
    - **Rules:** one change in five adds a rule to a `.gitignore`, removes one, or creates a new `.gitignore`. Many of the new rules are about a file that another change touches, such as `build/` for a file `build`. No rule matches a whole repository, because nothing else could be seen in it then.
    - **Second changes:** many files are changed twice. The two are one entry in the list of changes, so that any part of the list can still be made without the rest.
    - **A known defect does not hide a new one.** `KnownDifference` recognizes T9.57. The report counts such a difference apart, and the test does not fail for it.
    - **A shorter list for a difference.** A rule and the file it is about can be far apart in the list. After halving it, the test also leaves out one change after the other.
  - **Left out:**
    - a file replaced by a link (T9.38), a repository inside the repository (T9.23), and a `!` rule in a `.gitignore` that is not in the index, because each is a known difference;
    - a folder that is renamed, deleted or replaced by a file, `git add -N`, a sparse checkout, and changes of `.gitattributes`;
    - a merge that stopped. The script scenarios cover it with real Git.
  - **Proof.** All 21 repositories, seeds 1 to 15 for the 14 small ones and 1 to 3 for the 7 large ones, 231 changed clones:
    - T9.57 shows in 36 of them, in 15 repositories. Before, it was 1 of 147.
    - Two mistakes that nobody knew: T9.59, twice in Ansible, and T9.60, once in dotnet/runtime. The test stays red on these three clones until the two are fixed.
    - No other difference from Git.
- [ ] **T9.59 A `.gitignore` that is not in the index can ignore again what a `!` rule brings back.** Today the checks do not see that it does, and NoUntrackedFiles reports files that Git ignores.
  - **What is wrong.** The root `.gitignore` of a repository has the rules `*.md` and `!README.md`. Someone runs pytest, which writes a folder `.pytest_cache/` with a `README.md` and with a `.gitignore` of its own. That one holds the rule `*`, so Git ignores the whole folder, its `.gitignore` included:

    | | Answer |
    |---|---|
    | `git status --porcelain --untracked-files=all` | nothing |
    | Version 0.3.0 of the library | healthy |
    | The library today | NoUntrackedFiles fails and names `.pytest_cache/README.md` |

    - The repair of T9.22 gives the `!` rules back in the memory of libgit2, and a rule in memory beats every file. So it adds the rules of the deeper `.gitignore` files too, but only of those in the index. The one from pytest is not, and `!README.md` wins over its `*`.
    - Nobody stages such a file, so the false alarm stays. With `!.gitignore` in the root, NoUntrackedFiles names `.pytest_cache/.gitignore` itself.
    - NoTrackedIgnoredFiles makes the opposite mistake. A new `docs/.gitignore` with `*.rst` ignores the tracked file `docs/keep.rst`, which `!docs/keep.rst` in the root brings back, and the check passes. This one ends when the new `.gitignore` is staged.
    - The test on real repositories found it in Ansible, once its changes were aimed at the rules (T9.58). `RandomIgnoreRulesTests` cannot find it, because its trees have no `.gitignore` outside the index.
  - **What changes.** Spec first: "Not covered" loses the `.gitignore` that is not in the index. `DroppedIgnoreRules` reads those files too. The walk over the working tree has listed them by then, ignored ones included, so no second walk is needed. A dropped `!` rule in such a file then comes back as well, which was a known gap.
  - **Proof.** Two script scenarios, the folder of pytest and the new `docs/.gitignore`, with Git's own answer beside the result. `RandomIgnoreRulesTests` gets trees with a `.gitignore` that is not in the index, and has to fail without the change. The random changes of T9.40, which today stage every new `.gitignore` with a `!` rule because of the known gap, leave some of them unstaged, and the test finds no difference.
- [ ] **T9.60 A new file in an ignored folder is not reported when a `!` rule brings the folder around it back.** Today NoUntrackedFiles can report a file that Git ignores.
  - **What is wrong.** A repository has these rules, and tracks `src/debug/arch/t.txt` although the third one ignores its folder:

    ```text
    debug*/
    !src/debug
    /src/debug/arch/
    !keep.cpp
    ```

    A new file `src/debug/arch/keep.cpp` is ignored, because in Git a `!` rule brings back no file whose folder is ignored. NoUntrackedFiles reports it.
    - libgit2 drops `!src/debug`, so `UntrackedFiles` gives the rules back and walks `src/debug/` a second time. libgit2 goes into an ignored folder that holds a tracked file, and lets the `!` rule for the file win. `UntrackedFiles` removes such files from the first walk, and not from the second.
    - It is rare, and never the only failure: the tracked file in the ignored folder already fails NoTrackedIgnoredFiles. But the message tells the reader to deal with a file that needs nothing. Version 0.3.0 did not report this file, but took everything in `src/debug/` for ignored.
    - The test on real repositories found it in dotnet/runtime (T9.58).
  - **What changes.** `UntrackedFiles` removes the files in ignored folders from the second walk too, with the rules still in memory.
  - **Proof.** A script scenario with the rules above, with Git's own answer beside the result. In the test of T9.40, dotnet/runtime passes with seed 3.
- [ ] **T9.61 The name of a class says that it is a workaround (after T9.23, T9.32, T9.51 and T9.54).** Whoever updates LibGit2Sharp then sees in the list of files what may go.
  - **What is wrong.** A workaround is code that is here only because a library gives a wrong answer, such as libgit2, which reads the repository for the checks. Each one has a comment that starts with `Workaround`, and a test in `WorkaroundTests` that fails when a new version of the library is right. `AGENTS.md` asks for the name too, and only `MisreadIgnoreRuleWorkaround` has it. `DroppedIgnoreRules` and `IntentToAdd` read like parts of the library that stay.
  - **What changes.** Names, comments and tests only.
    - `DroppedIgnoreRules`, `IntentToAdd` and `PossibleIgnoreRules` go as a whole one day, so their names, and those of their test classes, get `Workaround` at the end.
    - The classes that the four tasks above bring are checked by the same rule, and get a comment and a test: `CorrectedIgnoreRules`, `FilesLeftOutInRoot` (libgit2 takes the root for ignored by `*/`), `WindowsJunctions` (libgit2 takes a junction for a file) and `UnfinishedSequence` (libgit2 does not report the rest of a cherry-pick of several commits).
    - `NoConflictsCheck` asks whether there is a conflict before it lists them, because LibGit2Sharp lists them slowly. The comment there becomes a `Workaround for speed` and names `CheckBenchmarks.NoConflicts`.
    - It comes after the four tasks because they change the same lines.
  - **Proof.** `WorkaroundCommentTests` finds a test for every comment, and no verified file changes.

## Phase 11: Performance

Goal: `Open` and `RunAll` together take 32 ms instead of 81 on this repository, and 0.9 s instead of 17.9 on 100,000 files, with LibGit2Sharp's public API alone. Then stop. The [review](review-2026-12-25.md) has the numbers, and the ideas it measured and rejected, with the reasons: ReadyToRun, native calls of our own, `FrozenSet`, a cache between runs, a second thread.

T11.3 to T11.5 and T11.11 to T11.13 make the library faster. T11.9 is about GitAssertions.Testing, the package that runs real Git for tests.

- [x] **T11.1 A benchmark project.** Every later task can show its numbers before and after, measured in the same way.
  - **What changed.** `GitAssertions.Benchmarks`, with BenchmarkDotNet, measures `Open`, each check and `RunAll`, on generated repositories of 200 and of 10,000 tracked files. It is built with the solution, and run by hand and not in CI.
    - Each is measured twice: warmed up, and as the first call of a process, which is what a test run pays.
    - `OpenAndRunAll` is a benchmark of its own, because the goal of this phase is set in it.
    - One more repository has `!` rules in 100 nested `.gitignore` files, for the cost of T9.22, and one benchmark runs `RunAll` 8 times at once.
  - **The first run.** On a laptop (i5-10210U, 4 cores, 8 threads, Windows 11, .NET 11.0.1, BenchmarkDotNet 0.16.0-preview.2), in ms: the mean when warm, the median of ten processes for a first call. The reports are in `benchmarks/GitAssertions.Benchmarks/Results/2026-12-26-T11.1`. These are the numbers from before T9.22.

    | | 200 files, warm | 200, first call | 10,000 files, warm | 10,000, first call | Allocated, 200 | Allocated, 10,000 |
    |---|---|---|---|---|---|---|
    | `Open` | 3.1 | 25.0 | 3.2 | 24.2 | 4 KB | 4 KB |
    | `NoUntrackedFiles` | 5.5 | 13.4 | 125 | 132 | 4 KB | 4 KB |
    | `NoUnstagedChanges` | 5.5 | 13.9 | 126 | 136 | 4 KB | 4 KB |
    | `NoConflicts` | 2.0 | 6.5 | 13.2 | 29.9 | 90 KB | 4.2 MB |
    | `NoOperationInProgress` | 1.6 | 3.8 | 1.6 | 3.6 | 3 KB | 3 KB |
    | `NoTrackedIgnoredFiles` | 10.6 | 21.1 | 414 | 450 | 127 KB | 5.9 MB |
    | `RunAll` | 25.1 | 43.0 | 696 | 720 | 229 KB | 10.1 MB |
    | `OpenAndRunAll` | 29.0 | 82.1 | 691 | 749 | 233 KB | 10.1 MB |

    - With the `!` rules, `NoUntrackedFiles` took 126 and `NoTrackedIgnoredFiles` 421, the same as without them, because nothing gave the dropped rules back yet.
    - Eight `RunAll` calls at once took 115 on 200 files, where one takes 25. So on four cores they are less than twice as fast as one after another. On 10,000 files they showed the same, and took 6 of the 20 minutes of a run, so that benchmark was removed.
  - **A global ignore file can be slow.** The benchmarks hide the user's git settings (`BenchmarkConfig`), because a global ignore file (`~/.config/git/ignore`) on a slow drive more than doubled the time of `RunAll`: 60 on 200 files and 1,969 on 10,000. `NoTrackedIgnoredFiles` alone took 39 and 1,686. The rules in the file do not matter, because the same file on the drive of the repositories cost nothing that showed. Reading its timestamp does: 10,000 reads took about 1,200 on the slow drive and 45 on the other, so libgit2 seems to check the file once for each tracked file. A user with such a file pays this.
  - **Do not compare the goal of this phase with the table.** It comes from times that include this cost: about 0.2 ms for each tracked file, and 0.04 here.
- [x] **T11.2 A performance test on a repository of 100,000 tracked files, run by hand.** It shows whether the checks can still be used on a very large repository.
  - **What was wrong.** Nothing measured one. NoTrackedIgnoredFiles asks libgit2 about each tracked file on its own, and the two checks of the working tree go through all of it, so a monorepo could take seconds.
  - **What changed.** `PerformanceManualTests` runs each check, and then `RunAll`, on four generated repositories. It writes each time to the test output, and fails when one takes more than 30 s, the timeout that every test here has. Results are not checked.
    - 100,000 tracked files in 1,000 folders, with nothing to report;
    - a copied repository, whose index is stale. It has 10,000 files, because on 100,000 `NoUntrackedFiles` alone took 98 s: libgit2 has to read every file again, at about 1 ms each. T11.8 covers that size;
    - 50,000 files in an ignored `node_modules`;
    - 10,000 untracked and 10,000 modified files, for the message.
  - **How to run it.** By hand, from time to time (README, Build). CI and a plain `dotnet test` skip it. It runs alone, because a time taken while other tests run measures them too.
  - **The first run.** On the machine of T11.1, a Release build, in ms. All four tests pass, in 2 min 39 s, most of it for making and deleting the repositories.

    | | 100,000 tracked | 10,000 copied, stale index | 50,000 in `node_modules` | 10,000 untracked and 10,000 modified |
    |---|---|---|---|---|
    | `NoUntrackedFiles` | 382 | 9,890 | 4 | 299 |
    | `NoUnstagedChanges` | 384 | 9,662 | 4 | 217 |
    | `NoConflicts` | 185 | 22 | 1 | 24 |
    | `NoOperationInProgress` | 1 | 1 | 1 | 2 |
    | `NoTrackedIgnoredFiles` | 4,525 | 540 | 9 | 458 |
    | `RunAll` | 5,360 | 19,481 | 19 | 857 |

    - `RunAll` on 100,000 files takes 5.4 s here. An earlier measurement, with `Open`, gave 17.9 s: it read the machine's Git settings, and with them the global ignore file of T11.1. These tests hide those settings from libgit2.
    - NoTrackedIgnoredFiles takes 12 times as long as NoUnstagedChanges, and the same on EF Core. T11.4 brings that down, and gives this test stricter limits.
- [x] **T11.3 Open the repository once, and ask a cheap question first.** The checks give the same answers, sooner.
  - **What was wrong.** `Open` opened the repository twice: once to see that it is valid, and once to see that it is not bare. NoConflicts listed the conflicts even when there were none, which is nearly always, and for that LibGit2Sharp creates an object for every entry of the index.
  - **What changed.** `Open` opens the repository once, and that answers both questions. NoConflicts first asks `Index.IsFullyMerged`, and lists the conflicts only when there are some.
  - **Proof.** On the machine of T11.1. No verified file changed, and the tests of `Open` pass as they were: three of them fail when the one opening does not tell a missing repository from a broken one.
    - **The benchmark**, in ms, before and after in turn, all medians. The reports are in `benchmarks/GitAssertions.Benchmarks/Results/2026-12-27-T11.3`.

      | | 200 files, warm | 200, first call | 10,000 files, warm | 10,000, first call | Allocated, 10,000 |
      |---|---|---|---|---|---|
      | `Open` | 3.5 → 1.7 | 35 → 23 | 3.5 → 1.7 | 24 → 22 | 3.5 → 3.1 KB |
      | `NoConflicts` | 2.6 → 2.0 | 8.5 → 5.1 | 15.6 → 10.4 | 33 → 14 | 4.2 MB → 2.3 KB |

    - **100,000 files**, two rounds in turn, warm, on a repository that has them in its index only: `NoConflicts` took 394 and 373 ms before, 191 and 134 after. It allocated 40 MB before and 2 KB after.
- [x] **T11.4 One walk over the disk instead of a question about every file.** On 100,000 files `RunAll` takes about 2 s instead of 5.5.
  - **What was wrong.** NoTrackedIgnoredFiles asked libgit2 about the tracked files one by one: does a rule ignore this one? In the review that took about 0.2 ms a file, 61% of the time on this repository and 95% on 100,000 files. (T11.1 explains why its own numbers are lower.)
  - **What changed.** The two checks that need the ignore rules open the repository a second time, with an index file that does not exist, so that nothing is tracked (`WorkingTreeWalk`). One walk then lists every file on disk that no rule ignores, and the real index says which of them are tracked:

    | The walk | Tracked in the real index | Not tracked |
    |---|---|---|
    | lists the file | healthy | NoUntrackedFiles reports it |
    | does not list it | NoTrackedIgnoredFiles asks libgit2 about it | healthy |

    The walk reads no file contents. So with a stale index only NoUnstagedChanges still reads every file, and `RunAll` takes half as long.
    - **Letter case.** The names on disk are matched to the index as git matches them (`GitPathComparer`): with `core.ignorecase`, the case of A to Z does not count, and that of `É` does.
    - **The rules that libgit2 drops** (T9.22) are not in the walk, because with them it takes three times as long. Only what the walk ignored, and what has the last name of a `!` rule, is asked about with them. When one of these is not ignored after all, the walk runs again with the rules.
    - **A tracked file that the walk does not list** can also be gone from disk, or left out by a sparse checkout. So NoTrackedIgnoredFiles still asks about each of these.
    - **A folder with a `.git` of its own over tracked files.** The walk stops there, and git does not. Only then does NoUntrackedFiles compare with the real index, as before.
    - **`IgnoredFolders`** stays. The files that the walk does not list still need it, and so does the grouping by folder.
  - **What it costs.**
    - NoUntrackedFiles by itself is slower, because the walk matches every file against the rules, and with the real index libgit2 matches only the untracked ones. T11.5 saves the second walk in `RunAll`.
    - On Linux, two names that are not valid UTF-8 and differ only in the invalid bytes now read as one. When git tracks one of them, NoUntrackedFiles does not report the other, which it did before. This stays so: such a name is a mistake in itself, and the check of T12.5 fails for the tracked one.
  - **Proof.** On the machine of T11.1.
    - **The benchmark**, in ms: the mean when warm, the median of ten processes for a first call. The library before and after ran in turn, one method at a time, because the machine was not idle. The reports are in `benchmarks/GitAssertions.Benchmarks/Results/2026-12-27-T11.4`.

      | | 200 files, warm | 200, first call | 10,000 files, warm | 10,000, first call | 10,000 with `!` rules, warm |
      |---|---|---|---|---|---|
      | `NoUntrackedFiles` | 9.6 → 16.6 | 23 → 32 | 205 → 225 | 202 → 249 | 197 → 188 |
      | `NoTrackedIgnoredFiles` | 12.7 → 10.6 | 20 → 34 | 460 → 183 | 533 → 236 | 452 → 196 |
      | `RunAll` | 26.3 → 27.8 | 51 → 57 | 732 → 473 | 778 → 530 | |

    - **100,000 files**, two rounds in turn, the median of three calls: `RunAll` took 5.5 and 7.0 s before, 1.9 and 2.3 s after. `NoTrackedIgnoredFiles` took 5.1 and 4.4 s before, 0.7 and 0.9 s after.
    - **Many ignored files beside the sources.** The first version asked libgit2 about every path that the walk ignored, and with 10,000 of them `RunAll` took 3.3 s instead of 0.25. That is why only the last names of `!` rules count now, and `PerformanceManualTests` has a fifth repository for it.
    - **T11.2** has its stricter limits: on 100,000 files a check may take 10 s instead of 30, and NoTrackedIgnoredFiles at most 6 times as long as NoUnstagedChanges. The copied repository keeps its 30 s, because NoUnstagedChanges takes 10 s there, and 20 on a busy machine.
    - **The same answers.** No verified file changed, and the random test of T9.22 passes, also its long run of 2,000 rule sets. New tests, Windows only: the letter case of a file, of a folder, of an accented letter, and of a folder that a `!` rule brings back.
    - **No index file is created.** `ReadOnlyTests` compares the names of the files under `.git` before and after `RunAll`. T9.14 compares their content too.
- [x] **T11.5 `RunAll` opens the repository once and walks the disk once.** The five checks no longer repeat each other's work, and `RunAll` takes about half as long.
  - **What was wrong.** `RunAll` ran each check as if it were called alone. So it opened the repository five times, and twice more for the walk of T11.4, which it did twice.
  - **What changed.** Inside one `RunAll`, all checks share one open repository, and the two checks of T11.4 share their walk and the entries of the index (`RepositoryContents`). Each part is read when the first check asks for it, so a skipped check costs nothing. T4.1 kept the checks apart, because sharing saved only four opens; now it saves a whole walk too. A check that is called by itself still opens the repository for itself, and `GitAssert` still keeps nothing open between calls.
    - **Rules in memory.** NoUntrackedFiles sometimes gives libgit2 the `!` rules back that it drops (T9.22), in the memory of the open repository. Shared, they reached NoTrackedIgnoredFiles, where they beat a `src/.gitignore` that nobody had added yet, and `RunAll` reported `src/run.log`, which git does not ignore. So `RunAll` removes such rules after each check.
    - **Every check skipped.** `RunAll` opens the repository even then, so it throws when the repository is gone. Before, it was healthy.
  - **Proof.** On the machine of T11.1.
    - **The same answers.** There are now two ways to run a check, the price that T4.1 names. So every test of a check, and every script, runs it both ways and fails when the answers differ (`BothWays`). The random test of T9.22 compares both with git, also in its long run of 2,000 rule sets. No verified file changed. The script `Nested_repository_and_new_ignore_file` is the case with `src/run.log`, and it fails when the rules stay.
    - **Parallel calls.** A test calls `RunAll` 32 times at once on one `GitAssert`.
    - **The benchmark**, in ms, before and after in turn. All are medians, because some runs were noisy: `OpenAndRunAll` on 10,000 files, warm, has a mean of 363 after the change and a median of 311. The reports are in `benchmarks/GitAssertions.Benchmarks/Results/2026-12-27-T11.5`.

      | | 200 files, warm | 200, first call | 10,000 files, warm | 10,000, first call |
      |---|---|---|---|---|
      | `RunAll` | 29.3 → 13.0 | 69 → 45 | 599 → 291 | 579 → 364 |
      | `OpenAndRunAll` | 30.0 → 18.6 | 83 → 68 | 478 → 311 | 562 → 400 |

    - **100,000 files**, two rounds in turn, one call each: `RunAll` took 2.0 and 2.1 s before, 1.2 and 1.4 s after.
- [x] **T11.6 `GitCli` starts the real `git.exe` (Windows).** Each git call in a test is about 23 ms faster.
  - **What was wrong.** The `git` on `PATH` is usually a small launcher, `Git\cmd\git.exe`, which starts the real git and waits for it. So every call paid for two processes.
  - **What changed.** `GitCli` asks git once where its own programs are (`git --exec-path`), and starts the `git.exe` in that folder from then on. When there is none, and on Linux and macOS, it starts the `git` on `PATH`, as before.
    - The launcher also puts git's own folders on `PATH`. The real git does that too, but only when `MSYSTEM` is not set, a variable that Git Bash sets. With it, git found neither `sh` nor the `true` that stands in for an editor, so `GitCli` removes it.
    - The question is asked without an inherited `GIT_EXEC_PATH`. Git sets that for a hook, and it can name another git.
  - **Proof.** One test shows that the program started is not the launcher, and one that the fallback works. On the machine of T11.1, `git status` takes 58 ms instead of 81 (30 calls each, in turn), and `GitAssertions.Tests` 15.8 s instead of 18.5 (three runs each, in turn). Measure from PowerShell: Git Bash puts the folder of the real git first on `PATH`, so there is no launcher to save.
  - **The performance tests of T11.2, again.** In ms, a Release build. The times are those of T11.2, give or take the noise, because only the tests start git, and the library does not.

    | | 100,000 tracked | 10,000 copied, stale index | 50,000 in `node_modules` | 10,000 untracked and 10,000 modified |
    |---|---|---|---|---|
    | `NoUntrackedFiles` | 386 | 10,133 | 5 | 357 |
    | `NoUnstagedChanges` | 358 | 9,831 | 4 | 237 |
    | `NoConflicts` | 203 | 37 | 1 | 41 |
    | `NoOperationInProgress` | 1 | 1 | 1 | 2 |
    | `NoTrackedIgnoredFiles` | 4,542 | 430 | 10 | 477 |
    | `RunAll` | 5,242 | 19,839 | 19 | 1,023 |

    A run just before this one, while the CPU was busy, gave 7,098 for `RunAll` on 100,000 files. So one run can be a third too slow: repeat it before you read a change into it.
- [x] **T11.8 A test of the worst case, a copied repository of 100,000 files.** So extreme a case can show a problem that a smaller one hides.
  - **What was wrong.** The index of a copied repository is stale, so libgit2 reads every file again in NoUnstagedChanges, the one check that still compares the disk with the index (T11.4). On 100,000 files that took 98 s, too long for the limit of T11.2, so that test copies only 10,000. Nothing covered the large copy.
  - **What changed.** One more test in `PerformanceManualTests`, run by hand and without a time limit. It runs the five checks and then `RunAll`, and writes each time to the test output.
    - It asserts that `RunAll` is healthy, with the snapshot that every healthy `RunAll` shares: a copy has no changes, so a file wrongly reported as modified fails the test. It asserts no time. Its timeout of 30 minutes only ends a hang.
    - It has a category of its own, `PerformanceExtreme`, so the run of T11.2 does not get longer. Each test of the class now names its category itself, because a category of the class would count for this test too. The large copy is built only when this test runs, and the smaller repositories are not built for it. The README (Build) says how to run it.
  - **Proof.** With a timeout of 5 s, put in for one run, the test failed at 5 s, so the timeout does end it. The first run, on the machine of T11.1, a Release build, in ms, one call each. "Before" is the last commit before T11.5 (`7831e71`), and "after" is the code of this task, one run after the other. Both are healthy, and each took under 5 minutes, with 3 of them for the checks.

    | | Before | After |
    |---|---|---|
    | `NoUntrackedFiles` | 1,004 | 1,226 |
    | `NoUnstagedChanges` | 83,788 | 84,391 |
    | `NoConflicts` | 249 | 92 |
    | `NoOperationInProgress` | 2 | 2 |
    | `NoTrackedIgnoredFiles` | 704 | 728 |
    | `RunAll` | 85,497 | 84,055 |

    - Nearly all of `RunAll` is reading the files, about 0.8 ms each, and T11.5 does not change that. What it saves, about a second on 100,000 files, is too little to tell from noise here.
    - "After" holds every change since that commit, not only T11.5. NoConflicts is faster because of T11.3.
- [ ] **T11.9 Release GitAssertions.Testing to the local folder feed (with T9.41).** The projects that use the package get the faster git calls of this phase.
  - **What changes.** One release for the whole phase, instead of one for each task. It does not wait for T11.8, which adds a test of the library and changes nothing in this package. As in T9.20, the release commit is tagged `testing-v<version>`, and packed with `dotnet pack src/GitAssertions.Testing -c Release -p:Version=<version> -o <folder>`.
  - **Proof.** A project that builds its test histories with git restores the new version from its `nuget-local/`, and its tests pass.
- [x] **T11.10 Benchmarks of `GitCli`, with the real git.** They show when a change makes the git calls of a test slower. T11.1 measures the library only.
  - **What changed.** `GitCliBenchmarks` measures `git status` on 200 files: one call, and eight at once, as tests that run in parallel make them. Each is measured warmed up, and as the first call of a process, in which `GitCli` also finds git and checks its version.
  - **Proof.** The benchmark shows a difference that is known to be there: "Launcher" is `GitCli` as it was before T11.6. The first run, on the machine of T11.1, with git 2.56.0.windows.4, in ms, the median; it takes 2 minutes. The report is in `benchmarks/GitAssertions.Benchmarks/Results/2026-12-26-T11.10`.

    | | Launcher | Now | Allocated, now |
    |---|---|---|---|
    | One call, warm | 87 | 64 | 177 KB |
    | Eight at once, warm | 301 | 213 | 1.4 MB |
    | One call, first of a process | 202 | 260 | 186 KB |
    | Eight at once, first of a process | 362 | 381 | 1.4 MB |

    The first call got about 60 ms slower with T11.6, because it asks git one more question. Each later call saves 23 ms, so a process gains from its fourth call on.
- [x] **T11.11 Make `GitPath` a class, and allocate less in `RunAll`.** The first `RunAll` of a test run is about 20 ms faster, and `RunAll` allocates almost a quarter less. A test process usually calls it once, so the first call is what a user waits for.
  - **What was wrong.** Two things, both in the library's own code:
    - `GitPath`, the type of every path in the library, was a struct. .NET ships its collections and LINQ compiled for classes, but for a struct of ours the JIT compiles them again in every process. That was at least 133 methods.
    - Some checks built more than they needed. To find that no names clash, as in nearly every repository, NoNameClashes built two sets and a lookup: 3.5 MB on 10,000 files.
  - **What changed.** The checks give the same answers.
    - `GitPath` is a class. That costs an object for each path, about 1 MB on 10,000 files.
    - NoNameClashes first asks a cheap question, as NoConflicts does since T11.3: does any name come in two spellings? One set answers it (`TrackedNames.HaveClash`), and only a yes leads to the full search.
    - The set of tracked paths and the list of them get their size at the start. The number of tracked files comes from the index, unless there is a conflict.
  - **Proof.** On the machine of T11.1. All tests pass, and no verified file changed. In a comparison run once, `HaveClash` and the full search agreed on 400,000 random indexes, of which 118,471 had a clash.
    - **The benchmark**, in ms, before and after in turn, all medians. The reports are in `benchmarks/GitAssertions.Benchmarks/Results/2026-12-29-T11.11`. The table shows the second round, and for NoNameClashes the only one.

      | | 200 files, warm | 200, first call | 10,000 files, warm | 10,000, first call | Allocated, 200 | Allocated, 10,000 |
      |---|---|---|---|---|---|---|
      | `NoUntrackedFiles` | 9.0 → 9.0 | 52 → 39 | 161 → 165 | 239 → 209 | 181 → 182 KB | 7.9 → 8.0 MB |
      | `NoTrackedIgnoredFiles` | 9.0 → 8.8 | 50 → 36 | 164 → 164 | 239 → 212 | 171 → 182 KB | 7.5 → 8.0 MB |
      | `NoNameClashes` | 2.0 → 2.0 | 18 → 9 | 22 → 19 | 55 → 39 | 167 → 104 KB | 8.0 → 5.3 MB |
      | `RunAll` | 13.1 → 12.7 | 67 → 48 | 291 → 285 | 407 → 350 | 265 → 201 KB | 11.7 → 9.1 MB |
      | `OpenAndRunAll` | 14.4 → 14.1 | 92 → 70 | 293 → 280 | 414 → 378 | 268 → 204 KB | 11.7 → 9.1 MB |

    - **Only the first call is faster.** Warm, the differences are noise: in the first round `RunAll` on 10,000 files took 284 before and 306 after.
    - **One run of the first round does not count.** NoUntrackedFiles on 10,000 files took 381 after the change, first call, and 200 warm, while other programs kept the machine busy. The second round did not repeat it.
    - **Two checks allocate a little more** when called by themselves, because of the objects for the paths.
  - **What is left.** On 10,000 files, about 7 of the 9.1 MB are objects that LibGit2Sharp makes, and most of the time is libgit2 reading the disk. More work on strings would gain little.
- [x] **T11.12 `RunAll` goes through the working tree once.** The first call on `dotnet/runtime`, with 58,000 files, takes 3.6 seconds instead of 14.8, and on `microsoft/vscode` 1.5 instead of 5.2.
  - **What was wrong.** libgit2 went through every folder up to three times, and that is most of the time of `RunAll` on a large repository:
    - once with an index that does not exist, for the untracked files. NoTrackedIgnoredFiles needed that walk too;
    - once with the real index, for the edited and deleted files;
    - once more without an index, when a `!` rule that libgit2 drops (T9.22, T11.4) brings a path back. `dotnet/runtime` has such a rule, `!src/coreclr/debug`, so for one folder with 270 files the library went through all 58,000 again.
  - **What changed.** `WorkingTreeWalk` asks libgit2 once, with the real index, and all checks take their part of that answer. A test of this repository fails when another class asks for a status.
    - `UntrackedFiles` corrects the answer where a `!` rule brings a path back. It looks again, but only into that file or folder. A repository with a rule that ends in a backslash or a tab (T9.52) is still looked at twice.
    - `PossibleIgnoreRules` compares the paths in the index with the ignore rules, so that libgit2 is asked only about the tracked files that a rule may match. The walk without an index was the shortcut for that before.
    - NoTrackedIgnoredFiles now reads a `.gitignore` that is not in the index, as Git does.
    - NoUnstagedChanges by itself reads no ignore rule, so it did not get slower.
  - **Accepted.** After copying a repository the index does not know the files on disk, and libgit2 reads each of them, at 1 to 2 ms a file. The same happens in WSL on a repository in a Windows folder, where reading a file takes much longer. NoUntrackedFiles and NoTrackedIgnoredFiles, each called by itself, now pay that too. `RunAll` always did. `git status`, run once, ends it for the system it runs on. T13.23 is about the two checks.
  - **Proof.**
    - **The same answers.** No verified file changed. A random test compares the untracked files with those of the way without shortcuts, and another one the new rule class with libgit2. New scenarios: a folder named `[id]/` that comes back, a rule `*` in `.git/info/exclude`, a new `.gitignore` that ignores itself, a sparse checkout, and a second worktree.
    - **The benchmarks**, before and after, in ms. Each number is the median of three calls: each the first one of its process, or all in one process after a warm-up. The table shows the second of two rounds, for which the machine had little else to do (8% of the processor in use before the old code ran, 20% before the new). The first round shows the same gains. The reports are in `benchmarks/GitAssertions.Benchmarks/Results/2026-12-29-T11.12`.

      | `RunAll` on | first call, before | after | warm, before | after |
      |---|---|---|---|---|
      | `dotnet/runtime` | 14,798 | 3,573 | 14,784 | 2,734 |
      | `microsoft/vscode` | 5,159 | 1,527 | 5,173 | 1,358 |
      | 10,000 files | 356 | 207 | 326 | 160 |
      | 200 files | 48 | 47 | 17 | 9 |
      | 10,000 files, a `!` rule brings a folder back | | | 494 | 153 |
      | 10,000 files, a sparse checkout | | | 693 | 66 |

    - **The same code twice** differed by 8% in the middle, by 17% for three in four benchmarks, and by 71% at most. So only a large difference in these reports counts.
    - **The accepted loss**, on a copied repository of 1,000 files, warm: NoUntrackedFiles 38 before and 2,224 after, NoTrackedIgnoredFiles 30 and 2,192. `RunAll` took 2,933 before and 2,187 after.
- [x] **T11.13 `RunAll` can be limited to named folders.** The first call on `dotnet/runtime` takes 0.5 seconds for one folder instead of 3.6 for all of it, and a team that shares a repository with others is not stopped by their files.
  - **What was wrong.** `RunAll` always went through the whole repository, also when a team works in one folder of it. It walked every folder for untracked files, and compared every tracked file with the disk. On a small repository nobody notices.
  - **What changed.** The owner of the test names the folders:

    ```csharp
    RunAllResult all = git.RunAll(new RunAllOptions { Folders = ["src/Billing/", "tests/Billing/"] });
    ```

    - NoUntrackedFiles, NoUnstagedChanges and NoTrackedIgnoredFiles look only there, and no other folder is opened. The files that lie directly in a folder above, such as `Directory.Packages.props` in the root, are checked too: whoever works in `src/Billing/` edits them as well.
    - The other checks still look at the whole repository, because they read little and concern the whole repository: a conflict or an unfinished merge blocks every commit, a name can clash in a folder above, and `MustBeIgnored` names its own paths.
    - The rules in the `.gitignore` files above a folder still count in it.
    - The message names the folders, also when all is healthy, as it names the skipped checks. A folder that is neither on disk nor in the index is an error, or a typing mistake would check nothing and pass.
    - **Not done: finding the folders with changes by itself.** Nothing in Git's data says where an unstaged or untracked file is. The index and the commits of the branch know the folders that were worked on, and miss a file left in any other. The time of a folder shows a file that was added or deleted, and misses one that was edited in place. So each source can overlook the forgotten file that the library is there to find.
  - **Accepted.** A submodule that lies directly in a folder above a named one is not checked, because it is a folder of its own.
  - **Proof.**
    - **Snapshot tests**: an untracked, an unstaged and an ignored tracked file, each inside and outside the named folders; a rule in the root that ignores a file in a named folder; a folder that does not exist.
    - **A random test** compares the limited walk with that part of the whole one. It found a mistake in the first version: when a `!` rule brought back a folder above a named one, all of that folder was checked. That case has a test of its own.
    - **The benchmarks**, in ms, whole repository and one folder in the same run. Each number is the median of three calls, as in T11.12, from the second of two rounds. The first round shows the same gains for the three large ones. The reports are in `benchmarks/GitAssertions.Benchmarks/Results/2026-12-29-T11.13`.

      | `RunAll` on | first call, whole | one folder | warm, whole | one folder |
      |---|---|---|---|---|
      | `dotnet/runtime`, `src/libraries/System.Text.Json/` with 1,019 files | 3,573 | 519 | 2,809 | 348 |
      | `microsoft/vscode`, `src/vs/editor/` with 1,355 files | 1,673 | 277 | 1,381 | 210 |
      | 10,000 files | 217 | 110 | 148 | 43 |
      | 200 files | 50 | 60 | 9 | 10 |

    - **On a small repository the option saves no time.**
    - **Without the option** nothing got slower: no benchmark was clearly slower than the code of T11.12 in both rounds. Other programs used 9% to 29% of the processor before the runs, so only a large difference counts.

## Phase 12: Options and file names

Linux keeps `Notes.txt` and `notes.txt` as two files. Windows, and macOS by default, can hold only one of them, and some names Windows does not allow at all. So a developer on Linux can commit a name that breaks the repository for a colleague on Windows, and nobody is told. This phase adds checks for such names, and corrects what the library says about them on Windows today.

- The new checks run in `RunAll` by default, because whoever makes the mistake on Linux sees nothing wrong and would never switch a check on. An owner can switch each one off (T12.1).
- They come before 1.0, because a new check in `RunAll` can turn a green build red. What is easy to add after 1.0 does not belong here.
- The examples below were tried on Windows and Linux, but not on macOS.

- [x] **T12.1 An owner can switch a check off in `RunAll`.** A team that works only on Linux does not have to care about names that only Windows refuses.
  - **What changed.** `RunAll` takes options. The first one is the checks to skip, and T9.35 added a second:

    ```csharp
    RunAllResult all = git.RunAll(new RunAllOptions { Skip = [GitCheck.NoNameClashes] });
    ```

    - `GitCheck` is an enum with a member for every check, so a typo does not compile. `NoNameClashes` joined it with T12.2.
    - `RunAll()` still runs every check, and a check that is called by itself always runs.
    - Other options can be added after 1.0 without breaking a caller (T13.5).
    - The message names the skipped checks, healthy or not, so a skip is never silent. `Results` leaves them out, and the header counts only the checks that ran.
    - When every check is skipped, the result is healthy, because nothing failed, and the message says "No Git checks ran.".
    - A failure message never suggests skipping: an agent told to make the tests green would do that first. The README explains the option instead.
    - Spec first (Public API, RunAll message, Configuration).
  - **Proof.** Tests: one check skipped, with a healthy and with a failing result; every check skipped; and every check that `RunAll` runs has its enum member.
- [x] **T12.2 A check for names that differ only in letter case, NoNameClashes.** A developer on Linux learns in their own test run that a colleague on Windows cannot work with these files.
  - **What is wrong.** On Linux both names exist, and `RunAll` is healthy. A Windows disk holds only one of them, and so does a macOS disk by default:

    | Tracked | What happens on Windows |
    |---|---|
    | `Notes.txt` and `notes.txt` | One of the files is missing, and Git shows a change that nobody made. |
    | A file `Docs` and a folder `docs/` | The file is missing, and Git shows it as deleted. |
    | `src/a.txt` and `Src/b.txt`, one folder spelled in two ways | Both files are in one folder. Git says nothing, on any system. |

    It takes no odd command to get there: when two branches each add one spelling, Git merges them without a conflict.
  - **What changed.** A new check, in `RunAll` by default, fails for all three.
    - The folder fails even when nobody uses Windows, because such names confuse people. It is rare: of 50 popular .NET repositories, two have such a folder, and none has two such files.
    - The check reads only the names in the index and never the disk, so every system gives the same answer. It compares them with `OrdinalIgnoreCase`. Two spellings of a folder are one entry, without the files below it.
    - Names clash only inside one folder. So below two spellings of a folder nothing is compared: a file that both hold, `Src/a.txt` and `src/a.txt`, shows up as the two folders.
    - The Fix works on every system, tried with git 2.56 on Windows and 2.34 on Linux. It runs in the root of the repository, because `git mv` takes no path that starts with `:/`.
      - For two files: `git mv -- Notes.txt <new name>`, then `git restore -- notes.txt <new name>`. The second throws away unstaged edits, so the message says so. The new name comes last, because a shell then refuses the line when it is pasted unchanged.
      - For a file and a folder, the folder is renamed, with `git restore -- docs` first: when Windows has the file `Docs` on the disk, `git mv` fails without it. Renaming the file instead could delete untracked files in the folder.
      - For a folder: `git mv -- Src/b.txt src/`, file by file. Moving a whole subfolder, `git mv -- Src/sub src/`, fails on Windows. When `src/` has a file of that name already, `git mv` on Windows replaces it and says nothing, so the message warns, and never offers that command.
    - A gap, accepted: on Windows, Git refuses to move a file from `É/` to `é/`. It loses nothing, and the command works on Linux.
  - **Proof.** Snapshot tests: the three cases above, by themselves and together, two names with a letter outside ASCII (`É.txt` and `é.txt`), and healthy repositories. A Windows disk cannot hold both names, so the tests add them with `git update-index --add --cacheinfo`. `NameClashCommandsTests` runs the offered commands with real git, and no file loses its text. In a repository of 100,000 files the check takes about 0.3 s by itself.
- [ ] **T12.3 No harmful command for clashing names (Windows and macOS, after T12.2).** Today the offered command can replace the text of one file with the text of another.
  - **What is wrong.** Your branch has `notes.txt`. On Windows you merge a branch that has `Notes.txt`, with another text. The disk now holds one file, with the text of `Notes.txt`, and the check says:

    ```text
    NoUnstagedChanges: 1 file has unstaged changes.
      deleted: notes.txt
    Fix:
      git add -- :/notes.txt
    ...
    ```

    The command stages the text of `Notes.txt` as the text of `notes.txt`, whose own text is then missing from the next commit. And the check still fails.

    The other way round, and after a fresh clone, the command changes nothing, and the check still fails. For a file `Docs` beside a folder `docs/`, `git add -- :/Docs` stages the deletion of the file.
  - **What changes.** NoUnstagedChanges leaves such a file out of every command, and points to NoNameClashes. Spec first.
  - **Proof.** Snapshot tests, Windows only: the merge above, and `Docs` beside `docs/`.
- [ ] **T12.5 A check for names that Windows does not allow.** One such file, committed on Linux, and nobody on Windows gets any file of the repository.
  - **What is wrong.** Someone on Linux commits `aux.cs`. There it works, and `RunAll` is healthy. On Windows, `git clone` stops before it writes a single file:

    ```text
    error: invalid path 'aux.cs'
    fatal: unable to checkout working tree
    ```

    It is rare: none of the 50 repositories of T12.2 has such a name.
  - **What changes.** A new check, which reads only the names in the index, as NoNameClashes does. It is a check of its own, because a team without Windows may want to skip only this one. Spec first, with its name and the list of what it refuses: what Git for Windows refuses, measured. So far, with git 2.56:
    - a name that Windows reserves, with any extension: `aux.cs`, `CON`, `com1.log`, `nul.txt`, `conin$`;
    - a character that Windows does not allow: `what?.txt`, `a:b.txt`, `a\b.txt`, and names with `*`, `<`, `|` or `"`;
    - a dot or a space at the end.

    It also refuses a name that is not valid UTF-8, such as `café.txt` with the `é` in Latin-1, from an old archive. Git for Windows takes that one, but writes it to disk under another name. So right after a clone, git shows the file as deleted, and an untracked `café.txt` beside it.

    T12.7 is about untracked files with such names, and shares the list.
  - **Proof.** Snapshot tests, one for each kind of name, added as in T12.2.
- [ ] **T12.6 A check for a rename that git hides (Windows and macOS).** You rename `Readme.md` to `README.md` on Windows, and nobody on Linux ever gets the new name.
  - **What is wrong.** When only the letter case of a name changes, git on Windows [keeps the old name](https://git-scm.com/docs/git-config#Documentation/git-config.txt-coreignoreCase). `git status` is clean, `git add -A` records nothing, and `RunAll` is healthy. The same goes for a renamed folder.
  - **What changes.** A new check compares the names in the index with those on disk. Its Fix is `git mv -- Readme.md README.md`, which records the rename.
    - The walk of T11.4 lists the names on disk already.
    - It reports what `git status` hides, so the spec says why. The README's point about such renames (T9.13) changes with it.
    - Names that NoNameClashes reports are left out.
  - **Proof.** Snapshot tests, Windows only: a renamed file, a renamed folder, and two clashing names, which stay healthy here.
- [ ] **T12.7 A file named `nul` is not offered to `git add` (Windows, with T12.5).** The command offered today fails every time.
  - **What is wrong.** Windows reserves the name `nul`. Agents create such a file by accident, because `echo x > nul` in Git Bash makes a real one. The Fix then fails:

    ```text
    git add -- :/nul
    error: short read while indexing nul
    error: nul: failed to insert into database
    error: unable to index file 'nul'
    fatal: adding files failed
    ```

  - **What changes.** NoUntrackedFiles leaves `nul`, `con`, `prn`, `aux`, `com1` to `com9` and `lpt1` to `lpt9` out of the command, and says why. Spec first.
  - **Proof.** A snapshot test, Windows only: `nul` next to a plain file.

## Phase 13: Nice-to-have

Picked up after 1.0, when needed. The spec (Checks) already has the Fix and the test scenarios of T13.1 to T13.4.

A new check here stays out of `RunAll()`, because after 1.0 it would turn a green build red. Whoever wants it calls it by itself, or names it in the options (`Include`, T13.13).

- [ ] **T13.1 A check for a file that was staged and then changed again, NoMixedStaging.** `git commit` takes the older, staged version of such a file, which is easy to miss.
  - **What changes.** A check for someone who keeps other unstaged edits on purpose and so cannot use NoUnstagedChanges, which reports these files too. It is not part of the default `RunAll`, or such a file would be printed twice.
  - **Proof.** Snapshot tests from the spec. NoUnstagedChanges already has two of these scenarios: staged and then edited, and staged and then deleted.
- [ ] **T13.2 A check that a branch is checked out, NotDetachedHead (off by default).** Work committed without a branch is easily lost.
  - **What is wrong.** After `git checkout <commit>` no branch is checked out, which Git calls a detached `HEAD`. A commit made there belongs to no branch: `git switch main` leaves it behind with only a warning, and `RunAll` is healthy the whole time.
  - **What changes.** A new check fails in that state. It is off by default for one more reason: GitHub checks out a pull request with a detached `HEAD`, so there it would always fail.
  - **Proof.** Snapshot tests from the spec. A new repository without a commit passes, because it has a branch already (an unborn `HEAD`).
- [ ] **T13.3 A check that the work is on the expected branch, OnExpectedBranch (with T13.5).** An agent told to work on `feature/login` can commit to `main`, and nothing tells you.
  - **What changes.** A new check compares the current branch with the one that the options of T13.5 name.
  - **Proof.** Snapshot tests from the spec.
- [ ] **T13.4 A check for a lock file that a crashed git left behind, NoStaleIndexLock (off by default).** Such a file stops every `git add` and `git commit`, and today `RunAll` is healthy.
  - **What is wrong.** Git creates `.git/index.lock` while it writes the index, and deletes it afterwards. When git is killed in between, the file stays, and the next command fails:

    ```text
    fatal: Unable to create '<path>/.git/index.lock': File exists.
    ```

  - **What changes.** A new check fails while the file is there. It is off by default.
  - **Proof.** The tests from the spec, one of them with real Git and a lock file that was left behind.
- [ ] **T13.5 More options for the checks (after T12.1).** An owner can then allow a path that would fail a check, such as a file that is untracked on purpose.
  - **What changes.** Two new properties of `RunAllOptions`: the allowed paths, and the expected branch (with T13.3).
  - **Proof.** The scenario that the spec marks *(later)*: an allowed path passes.
- [ ] **T13.6 A `git am` that stopped halfway is named (after T9.9).** The message then says what to run, as it does for a merge.
  - **What is wrong.** `git am` applies patches that came by email. When one does not fit, it stops, and the message is of little help:

    ```text
    NoOperationInProgress: a Git operation (ApplyMailbox) is in progress.
    Fix: run "git status" to see how to finish or abort it.
    ```

  - **What changes.** `ApplyMailbox` is named `git am`, with `git am --continue` as the command and the abort in words, as in T9.9. `ApplyMailboxOrRebase` keeps the message above: libgit2 reports it when it cannot tell `git am` from an old kind of rebase, so the library cannot either. Spec first.
  - **Proof.** Tests with real Git.
- [ ] **T13.7 A test with git's settings for large repositories.** The checks read such a repository correctly today, and no test makes sure that it stays so.
  - **What is wrong.** `git config feature.manyFiles true` makes git write the index in another format (version 4, with shortened paths and no checksum, `index.skipHash`) and remember which folders have no untracked files (the untracked cache). Large repositories and Scalar, git's tool for them, use it.
  - **What changes.** A script scenario, as in T5.3. It sets `feature.manyFiles` before the first `git add`, commits a file, edits it, and adds an untracked one.
  - **Proof.** Its verified file: `RunAll` fails NoUnstagedChanges and NoUntrackedFiles, exactly as with a plain index.
- [ ] **T13.8 Nothing gets into `main` while CI is red.** This is a setting on GitHub, branch protection, and not code.
  - **What changes.** `main` requires the three jobs of T8.1: `build-and-test (windows-latest)`, `build-and-test (ubuntu-latest)` and `build-and-test (macos-latest)`. GitHub knows a required job only by its name. So after a job or a platform is renamed, the old name is still required, and every pull request is blocked until the setting changes too.
  - **Proof.** A pull request with a failing job cannot be merged.
- [ ] **T13.9 The error for an impossible path names the right parameter.** Today it names one that `Open` does not have.
  - **What is wrong.** `GitAssert.Open("a\0b")` throws `Null character in path. (Parameter 'path')`. That text comes from `Path.GetFullPath`; the parameter of `Open` is `repoPath`.
  - **What changes.** `Open` catches this `ArgumentException` and throws one for `repoPath`, whose message says that the path is not valid.
  - **Proof.** A value test: `Open("a\0b")` throws with `ParamName` `repoPath`.
- [ ] **T13.10 A missing native library gives a clear error.** Today the message names an internal class that means nothing to the user.
  - **What is wrong.** libgit2 is a native library, with one file for each platform. On a platform without one, or in a trimmed publish that left the file out, the first check fails with a `TypeInitializationException` or a `DllNotFoundException`. Its text names `LibGit2Sharp.Core.NativeMethods`. `GitAssert` lets both through, because neither is an exception of LibGit2Sharp.
  - **What changes.** Both are thrown again as the `InvalidOperationException` that every failed read gives. The message names the platform (`RuntimeInformation.RuntimeIdentifier`) and says that the native libgit2 library could not be loaded. Spec first (Public API).
  - **Proof.** A value test: a call that throws each of the two gives that message.
- [ ] **T13.11 GitAssertions.Testing can hide your Git settings from the program you test.** The test then gives the same result on every machine.
  - **What is wrong.** Your own settings, such as a global ignore file, change what Git and libgit2 answer. `GitCli` hides them from the git it starts. But a test that starts another program which reads repositories through libgit2, such as the tool under test or a benchmark, has to find out by itself how to do that.
  - **What changes.** The package gives the environment variables to start that program with. They point to a folder that the caller names, which is empty or does not exist, so libgit2 finds no settings there. The API goes into the spec first (GitAssertions.Testing).
    - The variables are, on Windows, `HOME`, `USERPROFILE`, `HOMEDRIVE` with `HOMEPATH`, `XDG_CONFIG_HOME`, `APPDATA` and `LOCALAPPDATA`, and on Linux `HOME` and `XDG_CONFIG_HOME` (measured).
    - This needs no LibGit2Sharp, which the package must not depend on.
    - The benchmarks do it already (`BenchmarkConfig`, T11.1), and then use the package's version.
    - The package's README names the limits:
      - Git's system-wide settings are still read.
      - A program that uses these variables for something else, as NuGet does to find its packages, finds that folder there too.
      - It does not help libgit2 inside the test's own process: on Linux and macOS a variable that .NET sets does not reach native code. There `GlobalSettings.SetConfigSearchPaths` of LibGit2Sharp does it, as in `LibGit2Isolation`.
  - **Proof.** A test: a global ignore file matches a tracked file of a repository. A program started with the variables reads it, and NoTrackedIgnoredFiles passes. Without them it fails.
- [ ] **T13.12 A file such as `report (1).txt` gets a command.** Today the message calls this name unsafe in a shell, and leaves it to be handled by hand.
  - **What is wrong.** Only letters, digits, spaces and a few signs count as safe. That leaves out ordinary names that are safe in double quotes: `report (1).txt`, which a browser gives to a second download, a folder named `C#`, and names in Hindi or Thai, which need marks above or below their letters.
  - **What changes.** `(`, `)`, `#` and such marks (Unicode calls them combining marks) count as safe. Spec first (Shell-safe paths). With these names in double quotes, `git add` worked from bash, PowerShell 7, Windows PowerShell 5.1 and cmd. A name with `'` or `&` stays out, although it worked too: an agent often puts the whole command in single quotes, as in `bash -c '...'`, and a `'` in the name would end them.
  - **Proof.** Rows in the tests of the message, for names that are safe now and for names that stay unsafe.
- [ ] **T13.13 A check for changes that were stashed and forgotten, NoLeftoverStash (off by default, after T12.1).** An agent can put your edits aside with `git stash` and never bring them back, and nothing tells you.
  - **What is wrong.** `git stash` takes changes out of the files and keeps them on a list of its own. Say an agent stashes an edit of `Order.cs` to switch branches, commits something else, and stops there. The edit is now in no file and in no commit. `git status` says `nothing to commit, working tree clean`, and `RunAll` is healthy. Only `git stash list` shows it:

    ```text
    stash@{0}: WIP on main: 9fbcd5d Add order
    ```

  - **What changes.** A new check fails while the repository has a stash, and lists each one as `git stash list` does. Spec first.
    - `RunAll()` leaves it out. Many people keep a stash for weeks on purpose, and the check cannot tell such a stash from a forgotten one. Whoever wants the check calls it by itself, or adds it with a new property of `RunAllOptions`, which NoMixedStaging (T13.1) can use too:

      ```csharp
      RunAllResult all = git.RunAll(new RunAllOptions { Include = [GitCheck.NoLeftoverStash] });
      ```

    - The Fix offers a command to look at a stash, `git stash show -p "stash@{0}"`, and one to bring it back, `git stash pop "stash@{0}"`. PowerShell needs the quotes.
    - Looking comes first, because the changes may be back already. When `git stash pop` stops on a conflict, git keeps the stash, and a second `pop` would bring in the same changes again.
    - Deleting a stash is said in words and never offered as a command, as in T9.9. `git stash drop` makes the check pass at once, so an agent would paste it, and the work would be gone.
    - The README names two limits:
      - On CI the check always passes, because a clone has no stashes. It helps only on the machine where the stash was made.
      - All worktrees of a repository share one list of stashes, so a stash made in one of them fails the check in every other one.
  - **Proof.** Snapshot tests: no stash, one, and two; `RunAll()` with a stash is healthy, and with the option it fails. A test with real Git: a `git stash pop` that stopped on a conflict, which was then resolved and staged, still fails the check.
- [ ] **T13.14 A test for a repository whose path has a space and a letter such as `ł`.** Such paths are common, for example `C:\Users\Michał Test\repo`, and no test covers one.
  - **What is wrong.** It works today. But libgit2 converts every path to UTF-8, and no test would notice if that stopped working.
  - **What changes.** `TempRepo` can create its repository in a folder with a given name.
  - **Proof.** A test: a repository in a folder named `Michał Test` opens, and `RunAll` on it is healthy (`VerifyHealthy`).
- [ ] **T13.15 A test shows that a check closes the repository when it is done.** A repository left open cannot be deleted or moved on Windows, and no test would notice.
  - **What is wrong.** Git stores the contents of files either as loose objects, each in a small file of its own, or many together in a packfile (`.git/objects/pack`). Every cloned repository has packfiles. libgit2 keeps a packfile open once it has read from it, and Windows does not delete an open file. It never keeps a loose object open, and a new `TempRepo` has only loose ones. So a check that forgets to close the repository passes every test today.
  - **What changes.** Research first: how Git fills packfiles, and when libgit2 opens and closes them. Then a `TempRepo` helper that packs the repository's objects.
  - **Proof.** A test on a packed repository: right after a check, with nothing disposed, its folder can be deleted. The test must turn red when a `Repository` is kept in a field. libgit2 shares an open packfile across the whole process, so the test closes the `TempRepo`'s own `Repo` before it deletes the folder.
- [ ] **T13.16 An error names the Git feature that libgit2 cannot read (after T9.16).** The README lists these features (T9.26), but whoever meets one sees only the error.
  - **What is wrong.** These features give an error, the first three from `Open` and the last two from every check (libgit2 1.8.6):

    | Feature | libgit2's text | Turned off with |
    |---|---|---|
    | A SHA-256 repository | `unknown object format 'sha256'` | |
    | The reftable format | `unsupported extension name extensions.refstorage` | |
    | A worktree with relative paths, and its main repository | `unsupported extension name extensions.relativeworktrees` | |
    | Sparse index (`git sparse-checkout set --sparse-index <folder>`) | `unsupported mandatory extension: 'sdir'` | `git sparse-checkout reapply --no-sparse-index` |
    | Split index (`git config core.splitIndex true`) | `unsupported mandatory extension: 'link'` | `git config core.splitIndex false`, then `git update-index --no-split-index` |

  - **What changes.** Each error names its feature, in the format of T9.16, and the last two also name the commands that turn the feature off.
  - **Proof.** Value tests with real Git: each error gives its message, and after the commands for a sparse and a split index the checks read the repository.
- [ ] **T13.17 An ignored `node_modules` that is a link is not reported (Windows, after T9.23).** Today the check fails although `git status` is clean, and the command it offers fails too.
  - **What is wrong.** In a second worktree, `node_modules` can be a junction, a Windows link to a folder somewhere else. Git takes it for a folder, so the rule `node_modules/` ignores it. libgit2 takes it for a file, and a rule that ends in a slash does not match a file, so NoUntrackedFiles reports it. `git add` then refuses the path because it is ignored, and hints at `-f`, which would stage every file behind the link.
  - **What changes.**
    - For an untracked entry that is a junction, the check asks libgit2 again, with a slash at the end of the path.
    - .NET cannot tell that a link is a junction. So a link to a folder counts as one when its target is an absolute path ([prototype](review-2026-12-25-prototype.md)). A symbolic link with an absolute target is then taken for a junction too, which is rare, and the spec says so.
    - A junction that no rule ignores is still reported, but not offered to `git add`: the message says to add it to `.gitignore`, as in T9.23.
  - **Proof.** Snapshot tests, Windows only: a junction under the rule `link/`, under `link`, under no rule, and brought back by `!link/`; and a relative symbolic link under `link/`, which stays reported, as in `git status`.
- [ ] **T13.18 Ignore rules apply in the right order when a folder is spelled in two ways (Windows).** Today the checks can report a file that no rule ignores, and miss one that a rule does.
  - **What is wrong.** In git, the rules of a subfolder win over those of its parent. `DroppedIgnoreRules`, which gives libgit2 back the `!` rules it drops (T9.22), puts parents first by sorting the folders by name, and capital letters sort first. So when the index spells one folder both `src/` and `Src/`, the subfolder can come before its parent, and the parent wins:

    | Order | File | Rule |
    |---|---|---|
    | 1 | `Src/sub/.gitignore` | `!bin/` |
    | 2 | `src/.gitignore` | `bin/` |

    NoTrackedIgnoredFiles then reports a tracked `Src/sub/bin/run.txt`, and git does not. With the two rules swapped it misses the file, and git reports it. Linux is right: there these are two folders.

    NoNameClashes fails for such a repository too. But NoTrackedIgnoredFiles must still answer as git does, or its Fix stops tracking a file that no rule ignores.
  - **What changes.**
    - Sort by the length of the folder's path, which is a change of one line. A parent's path is always shorter than its subfolder's, and the order of folders that do not contain each other changes nothing. Tried out: both cases above, and the 40 random rule sets of T9.22, then match git.
    - Git on Windows also reads a file named `.GitIgnore`. The class looks for `.gitignore` only, so the dropped `!` rules of such a file stay dropped. It has to compare the name ignoring case, but only where git does (`core.ignorecase`): on Linux `.GitIgnore` is an ordinary file.
  - **Proof.** Tests for both checks that use ignore rules. They add the paths with `git update-index --add --cacheinfo`, because git on Windows keeps the spelling that the index already has:
    - one folder spelled in two ways, with the two rules as above, and swapped;
    - a `.GitIgnore`, on Windows and on Linux;
    - on Linux, two folders that differ only in case, each with a `.gitignore` of its own. This one passes already, because `Distinct` keeps both folders, and that must stay so.
- [ ] **T13.20 A rule that starts with a vertical tab or a form feed does not hang the tests.** Today NoUntrackedFiles never returns, and a test run waits until someone stops it.
  - **What is wrong.** A vertical tab and a form feed are control characters that most editors do not show. One can get into a `.gitignore` with pasted text. Git reads it as part of the name, so the rule matches nothing useful. libgit2 goes round in an endless loop at a line that starts with one. The loop is in native code, so not even the timeout of a test stops it. This is rare: no real repository with such a line is known.
  - **What changes.** To be worked out before the code.
    - Report it to libgit2, with the smallest file that shows it. The real fix belongs there.
    - Until a fixed libgit2 ships in LibGit2Sharp, the library can look for such a line before libgit2 reads the file, and throw an error that names the file and the line. It has to look at every `.gitignore` on disk, tracked or not, so measure first what that costs.
  - **Proof.** A test for each of the two characters gets the error instead of a hang. `IgnoreRuleSetGenerator` leaves both out of its typing errors today. Once libgit2 is fixed they go in, and `MistypedIgnoreRulesManualTests` ends in time.
- [ ] **T13.21 An empty repository inside the repository is reported (after T9.23).** Git calls it untracked, and today every check passes.
  - **What is wrong.** An agent runs `git init` in the wrong folder, such as `lib/`, and leaves it there. The folder then holds nothing but its `.git`:

    | | Answer |
    |---|---|
    | `git status` | `?? lib/` |
    | NoUntrackedFiles | healthy |

    libgit2 says nothing about a folder without a file, and does not see that this one is a repository. Nested repositories that hold a file are reported already. This is rare, and no work is lost.
  - **What changes.**
    - NoUntrackedFiles lists `lib/`. To be worked out first: how to find such a folder without a second walk over the working tree, which would cost more than the gap is worth. If there is no cheap way, the gap stays, and the spec already names it.
    - The message does not offer `git add` for it, because that fails: `'lib/' does not have a commit checked out`. T9.23 brings the text for a nested repository, which fits here too.
  - **Proof.** A script scenario with `git init lib`, where git's block and the `RunAll` result both name `lib/`. The benchmarks of `RunAll` are not slower.
- [ ] **T13.22 A `.gitignore` that a sparse checkout leaves out still counts.** Today NoTrackedIgnoredFiles can miss a file that its rules ignore, and NoUntrackedFiles can report one.
  - **What is wrong.** After `git sparse-checkout set src`, only `src/` and the files in the root are on disk, and the index still holds the rest. When a `.gitignore` is not on disk for that reason, Git reads it from the index. The library, and libgit2, read the disk only:

    | In the index, but not on disk | |
    |---|---|
    | `tools/.gitignore` | has the rule `*.txt` |
    | `tools/key.txt` | was added with `git add -f` |

    `git ls-files -i -c --exclude-standard` lists `tools/key.txt`, and NoTrackedIgnoredFiles is healthy. With `git sparse-checkout set --no-cone`, even the `.gitignore` in the root can be left out, and its rules count for the files that are on disk. NoUntrackedFiles then reports a new `src/new.txt`, which Git ignores.
  - **What changes.** `IgnoreFiles` takes the rules of such a file from the index, and the checks give them to libgit2 in memory, as they do with the `!` rules that it drops. To be worked out: how to tell such a file from one that somebody deleted, whose rules Git does not read. Git marks the first kind in the index (`S` in `git ls-files -t`), and it has to be tried whether LibGit2Sharp shows that mark.
  - **Proof.** Script scenarios with `git sparse-checkout`: the example above, a `.gitignore` in the root that is left out, and a deleted `.gitignore` without a sparse checkout, whose rules do not count.
- [ ] **T13.23 NoUntrackedFiles and NoTrackedIgnoredFiles read no file that they do not need (after T11.12).** On a copied repository, or in WSL on a Windows folder, each of them takes many times longer than it has to.
  - **What is wrong.** The index holds the size and the times of every tracked file, so that Git reads only a file that looks changed. After copying a repository they do not match, and libgit2 reads every tracked file. NoUnstagedChanges needs that, and so does `RunAll`. The other two ask only which files are untracked or ignored, but since T11.12 they get their answer from the same walk. On a copied repository of 1,000 files, in ms, each check called by itself:

    | | before T11.12 | today |
    |---|---|---|
    | NoUntrackedFiles | 38 | 2,224 |
    | NoTrackedIgnoredFiles | 30 | 2,192 |

    The same happens to someone who works on Windows and runs the tests in WSL, in the same folder under `/mnt/c`. Reading a file takes much longer there, so the tests that check this repository need a longer timeout. `git status` in WSL helps only until Git on Windows writes the index again, because each system makes it stale for the other.
  - **What changes.** To be worked out before the code.
    - Before T11.12 these two checks gave libgit2 an index that does not exist, so it compared nothing, and the library took the tracked files out of the answer. `WorkingTreeWalk` can do that again when one of them is called by itself.
    - That way is slower and takes more memory when the index does match, which is the usual case: 193 ms and 8 MB instead of 147 ms and 5 MB for NoUntrackedFiles on 10,000 files. So find out first whether the library can tell cheaply that the index is stale, and take that way only then. If it cannot, weigh the one loss against the other.
    - `RunAll` and NoUnstagedChanges stay as they are.
  - **Proof.** The benchmarks of a copied repository (`stale-index`) come close to the times before T11.12, and no other benchmark is slower. The tests of T11.12 give the same answers both ways, and `OneWalkTests` still passes.
