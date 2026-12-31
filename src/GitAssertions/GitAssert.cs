using System.Diagnostics;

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
/// It is made for a unit test that lives in the repository it checks. A check that finds a problem throws nothing: it
/// returns a result that says so, and the test asserts on that result. With xUnit:
/// <code>
/// RunAllResult all = GitAssert.Open(repoPath).RunAll();
/// Assert.True(all.IsHealthy, all.Message);
/// </code>
/// <para>
/// An instance holds only the repository's path, never an open handle: every call opens the repository, reads it, and
/// closes it again before it returns. So:
/// </para>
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
        var isBare = RepositoryReader.IsBare(fullPath);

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
        return Read(static repository => NoUntrackedFilesCheck.Run(new RepositoryContents(repository)));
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
        return Read(static repository => NoUnstagedChangesCheck.Run(new RepositoryContents(repository)));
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
    /// <c>git &lt;operation&gt; --continue</c> finishes it or <c>--abort</c> gives it up. The failure offers only the
    /// first as a command, because aborting throws away the conflicts resolved so far. A merge stopped before its
    /// commit, or a rebase stopped at an <c>edit</c> step, has no conflict and fails too.</item>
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
        return Read(static repository => NoTrackedIgnoredFilesCheck.Run(new RepositoryContents(repository)));
    }

    /// <summary>
    /// Checks that no two names Git tracks in one folder differ only in letter case. Linux keeps such names apart.
    /// Windows, and macOS by default, take them for one, so a colleague there cannot work with them.
    /// <list type="bullet">
    /// <item>Two files, <c>Notes.txt</c> and <c>notes.txt</c>: on Windows one is missing, and Git shows a change that
    /// nobody made.</item>
    /// <item>A file <c>Docs</c> and a folder <c>docs/</c>: on Windows one of them is missing, and Git shows its files
    /// as deleted.</item>
    /// <item>One folder in two spellings, <c>Src/</c> and <c>src/</c>: on Windows the files of both are in one folder,
    /// and Git says nothing. The failure lists the two spellings, and no file below them.</item>
    /// </list>
    /// The check reads only the names Git tracks, never the disk, so it gives the same answer on every system.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The repository cannot be read, for example because its folder was deleted after <see cref="Open"/>.
    /// </exception>
    public CheckResult NoNameClashes()
    {
        return Read(static repository => NoNameClashesCheck.Run(new RepositoryContents(repository)));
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
    /// <para>
    /// When <see cref="RunAllOptions.Folders"/> names a folder, <see cref="NoUntrackedFiles"/>,
    /// <see cref="NoUnstagedChanges"/> and <see cref="NoTrackedIgnoredFiles"/> look only there, and the message says so.
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// <see cref="RunAllOptions.MustBeIgnored"/> holds a blank path, or <see cref="RunAllOptions.Folders"/> names a
    /// folder that is neither on disk nor in the index.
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
            var contents = new RepositoryContents(repository);
            return (Checks: AllChecks.Run(contents, options), contents.TrackedFileCount);
        });

        return RunAllResult.Create(run.Checks, run.TrackedFileCount, Stopwatch.GetElapsedTime(start));
    }

    /// <summary>
    /// What <paramref name="read"/> finds in the repository, which is open only during the call
    /// (<see cref="RepositoryReader.Read"/>).
    /// </summary>
    internal T Read<T>(Func<Repository, T> read)
    {
        return RepositoryReader.Read(_repoPath, read);
    }
}
