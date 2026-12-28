using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

using GitAssertions.Checks;
using GitAssertions.WorkingTree;

using LibGit2Sharp;

namespace GitAssertions;

/// <summary>
/// Runs the Git checks on one repository. <see cref="Open"/> takes its folder, then each check looks for one kind of
/// problem, such as <see cref="NoUntrackedFiles"/>, and <see cref="RunAll()"/> runs them all. The repository is only
/// read, never changed.
/// </summary>
/// <remarks>
/// An instance holds only the repository's path, never an open handle: every call opens the repository, reads it, and
/// closes it again before it returns. So:
/// <list type="bullet">
/// <item>there is nothing to dispose;</item>
/// <item>an instance may be stored, and shared between tests that run in parallel;</item>
/// <item>the repository's folder can be deleted as soon as a call has returned.</item>
/// </list>
/// <para>
/// When reading the repository fails, for example because its folder was deleted after <see cref="Open"/>, the error
/// is an <see cref="InvalidOperationException"/>. It carries the message of the underlying Git library and nothing
/// else, so no type of that library reaches the caller.
/// </para>
/// </remarks>
public sealed class GitAssert
{
    /// <summary>
    /// Every check of <see cref="RunAll()"/>, in the order they run, with the member that skips it. The order is that
    /// of <see cref="RunAllResult.Results"/>, so changing it changes what a caller sees.
    /// </summary>
    private static readonly (GitCheck Check, Func<RepositoryContents, CheckResult> Run)[] AllChecks =
    [
        (GitCheck.NoUntrackedFiles, NoUntrackedFilesCheck.Run),
        (GitCheck.NoUnstagedChanges, static contents => NoUnstagedChangesCheck.Run(contents.Repository)),
        (GitCheck.NoConflicts, static contents => NoConflictsCheck.Run(contents.Repository)),
        (GitCheck.NoOperationInProgress, static contents => NoOperationInProgressCheck.Run(contents.Repository)),
        (GitCheck.NoTrackedIgnoredFiles, NoTrackedIgnoredFilesCheck.Run),
    ];

    private readonly string _repoPath;

    private GitAssert(string repoPath)
    {
        _repoPath = repoPath;
    }

    /// <summary>
    /// Takes the root folder of a Git repository, the one that contains <c>.git</c>, and keeps its full path. A
    /// relative path is resolved against the current directory once, here, so a later change of the current directory
    /// cannot point a check at a different folder.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// <paramref name="repoPath"/> is null or blank, holds no Git repository, or holds a bare one, which has no working
    /// tree for the checks to read. The folders above it are not searched, so a subfolder of a repository throws too.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The repository cannot be read, for example because its configuration is broken.
    /// </exception>
    public static GitAssert Open(string repoPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repoPath);
        var fullPath = Path.GetFullPath(repoPath);
        var isBare = WithoutLibGit2SharpExceptions(() => IsBare(fullPath));

        if (isBare is null)
        {
            throw new ArgumentException(
                $"\"{repoPath}\" is not a Git repository. Pass the folder that contains .git.",
                nameof(repoPath));
        }

        // Every check reads the working tree. Without this, a bare repository would pass here and fail every check.
        if (isBare.Value)
        {
            throw new ArgumentException(
                $"\"{repoPath}\" is a bare repository: it has no working tree for the checks to read. Pass the "
                + "folder of a clone that has one.",
                nameof(repoPath));
        }

        return new GitAssert(fullPath);
    }

    /// <summary>
    /// Checks that the working tree holds no file that Git neither tracks nor ignores, such as a file an agent created
    /// and never added. Each file is listed on its own, also inside a new folder, where <c>git status</c> names only
    /// the folder. Ignored files and empty folders pass, as they do in <c>git status</c>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The repository cannot be read, for example because its folder was deleted after <see cref="Open"/>.
    /// </exception>
    public CheckResult NoUntrackedFiles()
    {
        return Read(repository => NoUntrackedFilesCheck.Run(new RepositoryContents(repository, _repoPath)));
    }

    /// <summary>
    /// Checks that no tracked file differs from the index: every edit and every delete is staged.
    /// <list type="bullet">
    /// <item>A file moved without <c>git mv</c> is listed as its old path, deleted. Its new path is untracked, and left
    /// to <see cref="NoUntrackedFiles"/>, as in <c>git status</c>.</item>
    /// <item>Line endings and the executable bit follow the <c>core.autocrlf</c> and <c>core.filemode</c> settings, as
    /// in <c>git status</c>.</item>
    /// <item>Known gap: a file replaced by a symbolic link of the same name passes, although <c>git status</c> lists
    /// it.</item>
    /// </list>
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The repository cannot be read, for example because its folder was deleted after <see cref="Open"/>.
    /// </exception>
    public CheckResult NoUnstagedChanges()
    {
        return Read(NoUnstagedChangesCheck.Run);
    }

    /// <summary>
    /// Checks that no file has an unresolved conflict. A merge, pull, rebase, cherry-pick, revert, or stash pop that
    /// stops on a conflict leaves the file's conflicting versions in the index, and Git refuses to commit until the
    /// file is resolved and staged with <c>git add</c>. A file staged with conflict markers still in it passes, because
    /// Git no longer counts it as conflicted.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The repository cannot be read, for example because its folder was deleted after <see cref="Open"/>.
    /// </exception>
    public CheckResult NoConflicts()
    {
        return Read(NoConflictsCheck.Run);
    }

    /// <summary>
    /// Checks that no merge, rebase, cherry-pick, revert, or bisect is left open. The failure lists no file, because
    /// the operation belongs to the repository, not to a path.
    /// <list type="bullet">
    /// <item>A merge, rebase, cherry-pick, or revert stops halfway, usually on a conflict. It stays in progress until
    /// <c>git &lt;operation&gt; --continue</c> finishes it or <c>--abort</c> gives it up, and the failure names both
    /// commands. A merge stopped before its commit, or a rebase stopped at an <c>edit</c> step, has no conflict and
    /// fails too.</item>
    /// <item>A bisect stays open until <c>git bisect reset</c> ends it.</item>
    /// <item>Any other operation, such as <c>git am</c>, fails with a general message. It gives the name that libgit2,
    /// the library that reads the repository, has for the operation, and points to <c>git status</c>.</item>
    /// </list>
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The repository cannot be read, for example because its folder was deleted after <see cref="Open"/>.
    /// </exception>
    public CheckResult NoOperationInProgress()
    {
        return Read(NoOperationInProgressCheck.Run);
    }

    /// <summary>
    /// Checks that no file Git tracks matches an ignore rule. A rule hides only files Git does not track. So a file
    /// committed before its rule was added, or forced in with <c>git add -f</c>, stays tracked, and every change to it
    /// still shows up in a diff.
    /// <list type="bullet">
    /// <item>The rules are those <c>git ls-files -i -c --exclude-standard</c> reads: the repository's
    /// <c>.gitignore</c> files, <c>.git/info/exclude</c>, and the file <c>core.excludesFile</c> names.</item>
    /// <item>A file that a <c>!</c> rule brings back passes.</item>
    /// <item>An ignored folder, such as <c>bin/</c>, is listed as one entry with its file count. Any other file is
    /// listed on its own.</item>
    /// </list>
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The repository cannot be read, for example because its folder was deleted after <see cref="Open"/>.
    /// </exception>
    public CheckResult NoTrackedIgnoredFiles()
    {
        return Read(repository => NoTrackedIgnoredFilesCheck.Run(new RepositoryContents(repository, _repoPath)));
    }

    /// <summary>
    /// Runs every check and reports every failure at once. The checks run one after another, in a fixed order, and each
    /// gives the answer it gives when it is called by itself. A failing check does not stop the checks after it, so one
    /// run names every broken rule. It is faster than calling the checks one by one, because it opens the repository
    /// once and does the work they have in common once.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The repository cannot be read, for example because its folder was deleted after <see cref="Open"/>. The
    /// exception is that of the first check that cannot read it, and the checks after it do not run. A repository that
    /// one check cannot read usually fails the others too, so going on would only repeat the error, after each had
    /// spent its own time failing.
    /// </exception>
    public RunAllResult RunAll()
    {
        return RunAll(new RunAllOptions());
    }

    /// <summary>
    /// Runs the checks as <see cref="RunAll()"/> does, except those that <see cref="RunAllOptions.Skip"/> lists, for
    /// example <c>git.RunAll(new RunAllOptions { Skip = [GitCheck.NoConflicts] })</c>. The result holds only the checks
    /// that ran, and its message names the skipped ones, healthy or not. When every check is skipped, the result is
    /// healthy.
    /// <para>
    /// When <see cref="RunAllOptions.MustBeIgnored"/> lists a path, one more check runs before the others, and fails for
    /// each of its paths that Git does not ignore.
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// <see cref="RunAllOptions.MustBeIgnored"/> holds a blank path.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The repository cannot be read, as for <see cref="RunAll()"/>. That holds when every check is skipped too.
    /// </exception>
    public RunAllResult RunAll(RunAllOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Outside Read, so that the duration includes opening and closing the repository.
        var start = Stopwatch.GetTimestamp();
        var run = Read(repository =>
        {
            var contents = new RepositoryContents(repository, _repoPath);
            var results = new List<CheckResult>();
            var skipped = new List<GitCheck>();

            // First, so that its message stands above the one of NoUntrackedFiles, which offers to add the files.
            if (options.MustBeIgnored.Count > 0)
            {
                results.Add(MustBeIgnoredCheck.Run(contents, options.MustBeIgnored));
                repository.Ignore.ResetAllTemporaryRules();
            }

            foreach (var (check, runCheck) in AllChecks)
            {
                if (options.Skip.Contains(check))
                {
                    skipped.Add(check);
                    continue;
                }

                results.Add(runCheck(contents));

                // A check may have added ignore rules in memory (DroppedIgnoreRules). The next check must not see them:
                // rules in memory beat every .gitignore, even a new one that is not in the index and decides otherwise.
                repository.Ignore.ResetAllTemporaryRules();
            }

            return (results, skipped, contents.TrackedFileCount);
        });

        return RunAllResult.Create(run.results, run.skipped, run.TrackedFileCount, Stopwatch.GetElapsedTime(start));
    }

    /// <summary>
    /// Opens the repository, runs <paramref name="read"/> on it, and closes it before returning. Every check, and
    /// <see cref="RunAll()"/>, reads through here, so no handle outlives a call.
    /// <list type="bullet">
    /// <item><paramref name="read"/> must return finished data, such as a list or a count, never a lazy query over the
    /// repository: the repository is closed by the time the caller looks at the result.</item>
    /// <item>Do not keep the repository open in a field instead. Parallel tests may share one instance, and when one of
    /// them closed the repository while another was reading, the whole test process crashed: libgit2 is native code, so
    /// that is an access violation and not an exception.</item>
    /// </list>
    /// </summary>
    internal T Read<T>(Func<Repository, T> read)
    {
        return WithoutLibGit2SharpExceptions(() =>
        {
            using var repository = new Repository(_repoPath);
            return read(repository);
        });
    }

    /// <summary>
    /// Whether the repository in the folder is a bare one, or null when the folder holds no repository. One opening of
    /// the repository answers both questions, so <see cref="Open"/> does not ask <see cref="Repository.IsValid"/>
    /// first, which opens it too.
    /// </summary>
    private static bool? IsBare(string fullPath)
    {
        try
        {
            using var repository = new Repository(fullPath);
            return repository.Info.IsBare;
        }
        // Stryker disable once Block: without the return, the method still ends in null.
        catch (RepositoryNotFoundException)
        {
            return null;
        }
    }

    /// <summary>
    /// Runs <paramref name="call"/> and re-throws any LibGit2Sharp exception as an
    /// <see cref="InvalidOperationException"/> that carries only its message. LibGit2Sharp is an implementation detail:
    /// its exception types must not reach the caller, not even as an inner exception, which is why the original is
    /// not attached. Every LibGit2Sharp call goes through here.
    /// </summary>
    [SuppressMessage(
        "Design",
        "MA0054:Embed the caught exception as innerException",
        Justification = "The inner exception would hand a LibGit2Sharp type to the caller; only its message is kept.")]
    private static T WithoutLibGit2SharpExceptions<T>(Func<T> call)
    {
        try
        {
            return call();
        }
        catch (LibGit2SharpException exception)
        {
            throw new InvalidOperationException(exception.Message);
        }
    }
}
