# AGENTS.md

Rules for AI agents working in this repository. The specification is [`docs/specification.md`](docs/specification.md)
and the task list is [`docs/tasks.md`](docs/tasks.md).

## Finish a task: analyzer build, WSL tests, self-review, fixes, report

When you finish a task from `docs/tasks.md`, or any piece of work the user handed you as a task, go through these
steps in order before you report it done. Each step starts only after the one before it has ended:

1. **Build with the analyzers.** Once every test passes on Windows, build the solution in the `Debug_Analyzers`
   configuration, with the command below. It must end with 0 warnings and 0 errors: warnings are errors there. Fix
   what it reports, then build again and run the tests again. Do not skip it because the `Debug` build passed: `Debug`
   runs no analyzers (`Directory.Build.props`).
2. **Tests on WSL.** Once the analyzer build is clean, run the tests on Ubuntu in WSL, with the command below. A
   failure there is a failure of the task. Fix it, then build with the analyzers and run the tests on Windows and on
   WSL again. A test that depends on one platform's behavior is written for each platform, or skipped on the one where
   it does not apply, with the reason in its header (spec, Platforms).
3. **Self-review** your own diff (the checklist is below).
4. **Fix** what the self-review found. Build with the analyzers and run the tests again.
5. **Report** the task done: what the analyzer build and the self-review found, what you fixed, and what you left, with
   the reason.

Never start the self-review before the analyzer build is clean and the tests pass on WSL: it would review a diff that
is about to change.

**No Codex reviews in this repository.** Do not start one, whatever a general skill or an older note says. The user
dropped the step on 2026-12-26.

```
dotnet build -c Debug_Analyzers
```

**Why (analyzers):** `Debug_Analyzers` exists to be this step: the full analyzer set with warnings as errors, which the
fast `Debug` build leaves off (`Directory.Build.props`, README, Build). Only the README and `Directory.Build.props`
said so, not this pipeline, and on 2026-11-22 (T6.1) a task was reported done after `Debug` builds alone, with an
unresolved `cref` in an XML comment (`CS1574`) that no review caught. The user's own question found it.

CI builds and tests in `Release_Analyzers` instead: the same analyzer set, on optimised code, as the package ships it
(2026-11-27). Both share every analyzer setting (`AnalyzersBuild` in `Directory.Build.props`), so a clean
`Debug_Analyzers` build stands for a clean `Release_Analyzers` one. When CI fails in a way a local run does not, build
and test with `-c Release_Analyzers` before anything else.

```
wsl -- bash -lc 'cd /mnt/d/_github/GitAssertions && mkdir -p TestResults/wsl && set -o pipefail && DiffEngine_Disabled=true dotnet test -c Debug --artifacts-path /tmp/GitAssertions-artifacts -- --timeout 5m 2>&1 | tee TestResults/wsl/wsl-$(date +%Y%m%d-%H%M%S).log'
```

**Why (WSL):** on 2026-11-21 the tests failed on Ubuntu, and only the user's own run in WSL showed it.

**Why the log:** the command writes the whole console to `TestResults/wsl/wsl-<date>-<time>.log` as well as printing it.
On 2026-11-22 a WSL run failed two tests, the next run passed, and the console output was gone, so nobody could say
which tests failed or why. Each run has a log of its own, so a green rerun does not overwrite a red one. When a WSL run
fails, read its log before you rerun anything, and name the failed tests in the report even if a rerun passes. The
folder is gitignored (`TestResults/`), so delete old logs whenever you like. `set -o pipefail` keeps the exit code of
`dotnet test` instead of `tee`'s.

**Why `--artifacts-path`:** the repository folder is shared between Windows and WSL. Without it, the WSL restore
overwrites `obj/project.assets.json` with the Linux package folder (`/home/<user>/.nuget/packages/`), and the next
build on Windows, in Rider too, fails with `NETSDK1064: Package LibGit2Sharp, version 0.32.0 was not found` (2026-11-22).
With it, WSL keeps its own `obj` and `bin` in `/tmp` on the Linux side and leaves the Windows ones alone. If that error
shows up anyway, `dotnet restore` on Windows repairs it.

**macOS is not tested locally.** A pass on Ubuntu in WSL stands for a pass on macOS: assume it. The macOS leg runs
only on GitHub CI, so never report it as left open or as a gap, and do not ask for it. If it fails there, the user
reports it as a bug.

A question for the user does not hold up the self-review. A question usually means most of the job is done and the
answer touches a small area, so run the whole pipeline on what you have. Do not settle the question yourself: report it as
left, with the question, and ask in the report.

**A reviewer does not run this pipeline.** It belongs to the agent that did the work. An agent asked to review a
changeset reviews it and reports its findings: it does not go through these steps.

**Why:** on 2026-11-22 a reviewing agent read this section and started a review of its own from inside the review,
twice in a row.

**A follow-up is not a task.** When the user takes the work back and asks for a change on top of it, such as fixing a
test or renaming a class, that change is a fix. Make it, build with the analyzers, run the tests, and report. Do not
run the self-review again: it belongs to finishing a task, not to every request.

### Self-review checklist

Review your own diff, using the `code-review` skill where one is available. Work through its whole checklist, P0 to
P2 first, not only what the diff obviously touches:

- correctness and edge cases;
- concurrency and thread safety: what happens when an instance is stored, shared between tests that run in parallel,
  or disposed on one thread while another uses it;
- resource lifetime and disposal, including handles that outlive a call;
- exception handling, and whether an error message tells the caller what to do;
- single responsibility: did the responsibility of a class you added code to grow? If it did, move the new subject into
  a class of its own, with its constants and its explanation, as `CommandPath` holds everything about a path in a
  command. In doubt, extract. Leave the class whole only when the split does more than move code, such as passing
  state back and forth between the halves. The report gives the answer, also when no class needed a split.

Fix what you find, then report the findings you fixed and the ones you left, with the reason.

**Why:** in T2.1 the review skipped concurrency. A `GitAssert` shared by parallel tests and disposed by one of them
crashed the whole test host with a native access violation, and only a question from a human caught it.

**Why (single responsibility):** classes grew a few lines with each task, and no review objected, because each saw only
those lines in a class that was there already.

## Ask before you load the machine

The user works on this machine while you do, and other agents may be building, testing or timing benchmarks on it.
The builds and tests of the pipeline above need no question. Anything else that is heavy does: an experiment, a
comparison, a fuzzing or benchmark run, a large download, or a scan of a large folder.

- **Ask first, and name the load:** what it is for, how many workers, how much CPU to expect, how many minutes, and how
  much it downloads and onto which drive. Then wait for an explicit go, such as "run it".
- **A question or a comment on a plan is not a go.** "Is it worth running?", "we can do more of them" and "tests may
  time out, I know" are part of the discussion. Answer, and start nothing. In doubt, ask in one line.
- **Start small.** One worker, at below-normal priority, and never a download and a run at the same time. More only when
  the user agreed to it. Look at the CPU load of the whole machine right after the start, with the antivirus in it, and
  stop when it is higher than you said.
- **"Stop" means everything, at once.** Stop each process you started and its children, check that none is left, and
  start nothing new, not even to read the results. Stop only what you started.
- **Large data goes on `C:`,** in a folder of its own, and never on `D:`. `D:` is a small drive for code, and the temp
  folder is on it too, so name the folder on `C:` yourself. It is slower there, which is fine: a full `D:` is worse.
  Tell the user where the data is and how large, and delete it only when they agree.

**Why:** on 2026-12-29 the user asked whether a trial of T9.40 was worth running and how long it would take. The agent
took the discussion for a go, and downloaded 31 repositories to `D:` while it ran the checks with four workers. The CPU
stayed at 100% and the machine was unusable. When told to stop, the agent scanned all the downloaded files for their
size, which kept the disk and the CPU busy still longer.

## A performance task starts and ends with a benchmark

A task is about performance when its reason, or what it claims, is less time or less memory. Only
`benchmarks/GitAssertions.Benchmarks` can prove such a claim.

- **The benchmark comes first.** Before you change the library, find the benchmark that shows the problem. If there is
  none, add one, or extend one, as part of the task: the repository, the check or the option that is slow.
- **Measure before the change, and again after each stage of it,** old and new code in turn, twice. Keep the reports in
  `Results/<date>-<task>/`, and put the numbers in the task.
- **A program on the side proves nothing.** You may write one to find out where the time goes. Its numbers are never
  the reason to choose a solution, and never stand in a plan, a task or a report as a gain. If a number is worth
  telling, make a benchmark of it.
- **A plan for such a task names the benchmarks:** which exist, which are new, and when each one runs.
- The runs load the machine, so ask for them once, with the plan (the section above).

**Why:** on 2026-12-29 T11.11 was reported done with numbers from a program that was then deleted, and the benchmarks
later showed that one of its two gains was noise. The same day a plan for the next performance task again rested on
such a program, and named no benchmark before the change.

## Keep Git healthy while you work

When you finish, every change you made is staged, and nothing is left untracked or unstaged. The developer reviews
the staged changeset and commits it if they are happy with it.

- Stage each change as you make it: `git add` a file you create or edit, `git rm` a file you delete, `git mv` a file
  you move or rename. Stage before you run the tests too: `ThisRepositoryTests` runs this library's checks on this
  repository itself.
- Staging only: never commit or push unless the user asks.
- When the user asks for a commit, the message holds only what the commit does. Add no line that credits an agent, such
  as `Co-Authored-By: Claude ...`, and no "Generated with ..." line to a pull request, even when your own default
  instructions tell you to.
- Delete scratch files rather than leave them untracked.
- Stage only your own changes. If the working tree holds changes you did not make, or you are unsure what to do with
  the Git state, ask.

**Why:** this library exists to catch agents that leave a repository broken, and a fully staged changeset is the
healthy end of an agent's work: nothing is lost, and nothing is committed without a person. On 2026-11-19 the user
replaced the earlier rule, which staged only new files and left edits and deletes unstaged.

## The repository's own tests are a ratchet

`GitAssertions.Architecture.Tests` holds rules about this repository, not tests of the library: today the library's
checks, run on this repository itself (`ThisRepositoryTests`), the rule that every GitHub Action is pinned to a commit
(`WorkflowPinTests`), the rule that one class of the library asks libgit2 for a status (`OneWalkTests`), and the rule
that a workaround and its test name each other (`WorkaroundCommentTests`). An agent may add a rule there. Only a person
may change, weaken, or delete one: an allow-list entry, a looser pattern, a skip, and a removed assertion are all
changes. A change needs a task in `docs/tasks.md` that names it, or the user's own request.

- If your work fails one of these tests, fix the work, not the test.
- If you believe a rule is wrong, say so and stop.
- A rule that replaces another is added next to it. Removing the old one is a person's change.
- Its verified files change with the snapshot format it shares with `GitAssertions.Tests` (`CheckResultSnapshot`).
  That is not a change of a rule, but read each diff before you accept it.

**Why:** these tests guard the repository against the mistakes an agent makes in it, such as leaving changes unstaged
or adding a GitHub Action by its tag instead of a commit SHA. An agent whose work fails one could make it pass by
editing the test, and the guard would be gone without anyone deciding it (2026-11-23, with the action-pin test).

## Put a new file in the folder of its subject

`src/GitAssertions` is grouped by subject, and the namespace follows the folder:

- the root: every public type, in the namespace `GitAssertions`, and `LineBreak` and `GitPath`, which more than one
  folder uses;
- `Checks`: one class for each check, and `AllChecks`, which runs them for `RunAll`;
- `Findings`: what a check found wrong, as data: the paths, and what happened to them. How it is printed goes into
  `FailureMessages`;
- `Fixes`: what a failing check advises, and how a command in it is written. A check whose advice outgrows its class
  gets a `<Check>Fixes` class here;
- `FailureMessages`: what prints the message of a failing check, and the message of `RunAll`;
- `IgnoreRules`: the ignore rules: where they are, what one matches, and where libgit2 reads them differently from Git.
  A class about a rule, or about a part of one, has `IgnoreRule` in its name, not another word such as `Pattern`;
- `WorkingTree`: what else the checks read from a repository: its index and its files on disk.

`tests/GitAssertions.Tests` has the same folders, and a test class goes into the folder of the type it tests. A test of
a public type, of `RunAll`, or of the library as a whole stays in the root. `Infrastructure` holds the test helpers and
their own tests, and `Scripts` the script scenarios. Helpers that serve one test class only get a subfolder of
`Infrastructure`, as `RealRepositories` has those of `RealRepositoriesManualTests`.

- `FailureMessages` uses `Fixes`, and both use `Findings`, never the other way round, not even in a `cref`. The same
  goes for `WorkingTree`, which uses `IgnoreRules`.
- A public type never moves into a folder's namespace: that breaks the code of every user.
- A verified file moves with its test class, because Verify looks for it beside the class. So the tests of one check
  stay in one folder, where they share its `<Check>.IsHealthy.verified.txt`.
- An explicit test goes into a class of its own whose name ends in `ManualTests`. Workaround: Stryker.NET handles
  explicit tests wrongly, and a run of it leaves them out by that name (README, Build).
- The tests of the package `GitAssertions.Logging` go into the folder `Logging`.
- No folder named `Helpers`, `Common`, or `Utils`: it says nothing about what belongs in it. No folder named
  `Repository` either: its namespace would hide LibGit2Sharp's `Repository` class.

## Mark every workaround, so that it can be deleted one day

A workaround is code that is here only because a library or a tool gives a wrong answer, lacks something, or is far too
slow. Most are for libgit2, the C library inside LibGit2Sharp. `git grep Workaround` lists them all.

When you write one:

- **The test.** `tests/GitAssertions.Tests/WorkaroundTests.cs` asks the library alone, with no code of this repository in
  between, and expects its wrong answer. The name says who and what: `LibGit2_DropsNegatedRule`. Ask the real Git first,
  so that you know the answer is wrong. The test fails on the day a new version is right.
- **The comment** starts with `Workaround`, the name of that test in parentheses, and a colon. It says what the library
  does wrong, with a link to the issue if there is one, and what to delete once it is right. When only a part of a method
  goes, the comment stands at that part. `WorkaroundCommentTests` fails when a comment in `src` and a test do not name
  each other.
- **The name** of a class or a method ends in `Workaround` when it goes as a whole: `MisreadIgnoreRuleWorkaround`. One
  that stays, and only loses a part, keeps its name.
- **A library that is too slow** has no test that can tell. The comment starts with `Workaround for speed`, and names the
  benchmark that shows it: `Workaround for speed (CheckBenchmarks.NoTrackedIgnoredFiles):`.
- **Outside `src`,** as in a build file, the comment starts with `Workaround:`, and says how to see that it can go.

```csharp
// Workaround (LibGit2_BringsBackFileInIgnoredFolder): asked about a file, libgit2 lets a "!" rule that matches it win
// over the ignored folder. Once it does not, the second question is enough.
```

What Git itself does is no workaround, however odd it is. Neither is an error of a library that nothing here makes up
for: that is a `Known gap` or a `Known defect` in a comment.

When a library is updated:

- **A test in `WorkaroundTests` fails:** the library is right now. Search `src` for the name of the test, delete what the
  comment says, and delete the test, all in one change. Never change the answer that the test expects to make it pass.
- **The other tests stay as they are.** They pin what Git does, and they show that the code was not needed any more. If
  one of them fails without the code, the library is right only in some cases. Put the code back, and give the test in
  `WorkaroundTests` a case that is still wrong.
- **LibGit2Sharp got faster:** leave the code of a `Workaround for speed` out, and run its benchmark. It goes when the
  time stays about the same.

**Why:** the library makes up for several errors of libgit2, and only one class said when it can go. An update that
repairs an error breaks nothing, so nobody would notice, and the code would stay for good (2026-12-31).

## GitAssertions.Logging stays small: few tests, no Stryker.NET

`GitAssertions.Logging` is a helper that writes a log for whoever tests the library.

- Never run Stryker.NET on it: a run mutates `GitAssertions` and `GitAssertions.Testing` only.
- Its tests (`LoggedGitAssertTests`) stay few. Add one for a bug that lost or broke entries, not for coverage.
- The other tests of this repository do not use it. They break small repositories on purpose, and would bury the runs
  that a person looks for in the log. `ThisRepositoryTests` and a test on real repositories do.

**Why:** a mistake in it costs a log entry, never a wrong answer about a repository, so the time is better spent on the
checks. The user decided this on 2026-12-29.

## The comment on a type gives a newcomer the context

Someone who opens one file has not seen the rest of the repository. So the comment on every type, in `src`, `tests` and
`benchmarks`, answers these questions, unless the name of the type already does:

- What is this thing, and where does a user of the library, or a developer of it, meet it?
- Who does what: the library, the test, git, or the person or agent who reads the message?
- What does a word mean that is only used here, such as "entry" or "fix command"?

Keep it short. A sentence or two for a question is enough, with a small example where it says more than words
(`CommandPath` has one). The comment stands alone: it names no task, and points to a document only when the reader
needs it.

**Why:** whoever writes a comment knows the context and leaves it out. The one on `CommandPath` once spoke of pasting a
command into a shell, and never said that the command is text in the message of a failed test, which neither the
library nor the test runs. A reader who knew only that the library runs in unit tests could not follow it.

## Check tests are snapshot tests

Every test that runs a check ends in a `CheckResultSnapshot` call and asserts nothing else: the whole `CheckResult`
(rule, health, files, message) is pinned in a `.verified.txt` file beside the test class. Read the
`snapshot-tests-csharp` skill before writing or changing one. In this repository:

- Run the check with `BothWays.Run(repo.Root, static git => git.<Check>())`. It runs the check by itself and in
  `RunAll`, which shares one open repository between all checks, and fails when the two answers differ. A new check
  also goes into the list in `BothWays.RunAll`, which does the same for every script. `MustBeIgnored` is the exception:
  it runs only in `RunAll`, with its option, so its tests take its result from there.
- A failing scenario ends in `CheckResultSnapshot.Verify(result)` and has a verified file of its own. A theory whose
  rows must all fail in the same way ends in `CheckResultSnapshot.VerifySameForEveryRow(result)`, and has one file.
- A healthy scenario ends in `CheckResultSnapshot.VerifyHealthy(nameof(GitAssert.<Check>), result)`. Every healthy
  scenario of a check, in any test class, shares one file, `<Check>.IsHealthy.verified.txt`, because a healthy result
  is the same whatever the scenario.
- `RunAll` is covered the same way: `CheckResultSnapshot.Verify` and `CheckResultSnapshot.VerifyHealthy` take a
  `RunAllResult` too. A healthy `RunAll` ends in `VerifyHealthy(nameof(GitAssert.RunAll), result)` and shares
  `RunAll.IsHealthy.verified.txt`. Each result is one line with its files below it, and its own message is left out:
  the check's tests pin it, and the `RunAll` message repeats every failing one. A `RunAll` that skips checks names them
  in its message, so it ends in `Verify` and has a verified file of its own, healthy or not.
- Script scenarios are the exception to the shared healthy file. In `tests/GitAssertions.Tests/Scripts`, each
  `ScriptTests.<Name>.script.txt` builds a repository with the real git CLI, one line at a time (see `GitScript`):
  `git <arguments>`; `echo <content> <path>`, which writes the content and an LF to the file; `append <content> <path>`,
  which adds the content and an LF to its end; `unix2dos <path>` and `dos2unix <path>`, which rewrite the file with
  every line break as CRLF, or as LF; and `#` comments. Everything but `git` runs in-process, so there is no shell:
  `>`, `>>` and globbing mean nothing, and `bin/*` is just a word. A word with spaces goes in double quotes
  (`echo "* text=auto" .gitattributes`); quoted content cannot hold a double quote, and a malformed line throws
  naming the script and the line. `ScriptTests.<Name>.verified.txt` beside it holds git's
  own answer about the finished repository (`git status --porcelain --untracked-files=all` and
  `git ls-files -i -c --exclude-standard`, each command on a line ending in `:`, then each line git printed, indented
  by two spaces), a line of `---`, then the `RunAll` result, healthy or failing. The `---` keeps a command that printed
  nothing from reading as the first line of the result (`git ls-files ...: IsHealthy: False`). Both start with the class name, so the IDE nests them
  under `ScriptTests.cs` like any snapshot test's verified files. A scenario is those two files and no code:
  `ScriptTests` plays every script in the folder. Write both blocks by hand first. Git's lines and the `RunAll` result
  must tell the same story, and a person compares them, not the code (a staged change fails no check, so the mapping is
  not one-to-one): a script whose git block disagrees with its `RunAll` result is a finding to report and decide with
  the user before the library changes. Never scrub git's block, and never skip a script because two git versions print
  it differently: that is a finding too. Here a healthy result is pinned per script, duplicates and all, so a scenario
  reads as one self-contained pair, and the expectation always comes from that file. Never pick the shared healthy file
  from the actual result: a script that should fail but comes out healthy would then pass.
- Choose by what the scenario needs. A C# test with `TempRepo` suits a state libgit2 can set up and a test that
  names one check. A script suits a story a person or agent would type with git, and anything libgit2 cannot set up
  the way git does.
- Write the `.verified.txt` by hand first, a failing check's from the spec's template and example message, then make
  the code match it. Never accept a first-run received file unread.
- Run tests with `DiffEngine_Disabled=true`, so a mismatch opens no diff tool on the user's desktop.
- Stage verified files with their test, rename them with the test (`git mv`), and never commit a `.received.*` file.
- Verify is pinned exactly, `[32.0.0]`, the last free version: the next version is not free. Do not upgrade it
  without the user's decision on the fee (see `Directory.Packages.props`).

Tests of `Open`, of exceptions, and of `CheckResult` itself stay value tests with Shouldly. So does a test that runs
checks only to drive the library through a scenario and proves something else, such as that no hook or filter ran: it
asserts only that, never the check's result (`RepositoryCommandsTests`). A snapshot there would suggest the test is
about the result, and would repeat the check tests that pin it.

## Make every lambda that can be static `static`

Review every lambda and anonymous method you write or touch. If it captures nothing (no local, no parameter, no
`this`), mark it `static`:

```csharp
commits.Select(static commit => commit.MessageShort);   // captures nothing
files.Where(file => file.StartsWith(prefix));           // captures prefix, so it cannot be static
```

**Why:** a `static` lambda cannot capture anything by accident, and the compiler rejects a later edit that would
make it capture, so it can never quietly start allocating a closure. The rule is IDE0320, configured at warning in
`.editorconfig`, but the SDK build does not run it (checked on SDK 11.0.100): only Rider's inspection reports it. So
the build will not catch a miss, and it stays a review step.

## Read text as a span, and make a string only to keep it

- A method that only reads text takes a `ReadOnlySpan<char>`. Its caller passes a string as it is, because the
  conversion is implicit and free. Inside, slice the span: no `Substring`, and no `AsSpan()` in every line.
- Make a string only of what is kept: a field, a key, a finding, or an argument of LibGit2Sharp, which takes strings.
- Look up a part of a text in a set or a dictionary of strings with `GetAlternateLookup<ReadOnlySpan<char>>()`. It
  copies nothing (`IgnoredFolders`).
- A method with `yield`, or a lambda, cannot hold a span. Pass a `ReadOnlyMemory<char>` there, as
  `GitPath.FolderPaths` does. Never store one in place of a string: `AsSpan()` on a string costs nothing, and two
  memories are equal only when they are the same place in memory, so a set of them does not compare the text.
- **Name the comparison wherever the argument is a string:** `StringComparison.Ordinal` or `OrdinalIgnoreCase` in a
  call, a `StringComparer` in a set or a dictionary of strings. Without one, `StartsWith`, `EndsWith` and `IndexOf` go
  by the culture of the machine.
- **Search for one `char` on a span, without a comparison.** It always goes by the character code. Do not add a
  `StringComparison` to a `char`: `EndsWith('/', StringComparison.Ordinal)`, and the same of `LastIndexOf` and of
  `IndexOf` with a start, exist only in .NET 11, and the library must stay easy to build for .NET 10.
- Split a `.gitignore`, or what git prints, with `Split(LineBreak.Lf)`, never with `EnumerateLines()`, which ends a line
  at a form feed and other characters too. Git ends it at a line feed only.

```csharp
public static IgnoreRule? Parse(string line)              // a string for each line, and one more for each "!" rule
public static IgnoreRule? Parse(ReadOnlySpan<char> line)  // a string only for a line that is a rule
```

**Why:** the code went back and forth between strings and spans: a method took a string, turned it into a span several
times, and cut new strings from it to compare them once. The user found it in `GitPath` and in what is now
`MisreadIgnoreRuleWorkaround` on 2026-12-29. It is a rule about clear code first: most of what `RunAll` allocates comes
from LibGit2Sharp, so claim a gain in speed only with the benchmarks.

## Write line breaks with the constants, never as `"\n"`

Never write `"\n"`, `'\n'`, or `"\r\n"` in C# code. Pick by what the text is for:

- Content of a file, or a string, that must hold one particular line break on every system: the constants in
  `src/GitAssertions/LineBreak.cs`, `LineBreak.Lf`, `LineBreak.Cr`, and `LineBreak.CrLf`. The test project imports them
  with `global using static` (`GlobalUsings.cs`), so a test writes `Lf`, `Cr`, and `CrLf` and builds the content with
  constant interpolation, which `[InlineData]` accepts: `$"one{Lf}two{CrLf}three{Lf}"`.
- Text for a person on the current system, such as what a test writes to its output: `Environment.NewLine`.

```csharp
await File.WriteAllTextAsync(path, $"line{CrLf}", cancellation);   // a file that must be CRLF on Linux too
output.WriteLine($"{command}{Environment.NewLine}exit code {code}");   // output for the reader
```

**Why:** `Environment.NewLine` is LF on Linux, so a test of CRLF handling that used it would pin different bytes on each
system. A literal says nothing about which break the test means and is easy to get wrong in one place. The constants
say it by name, and the compiler checks the spelling (2026-11-22, T5.6).
