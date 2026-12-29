using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// The part of a repository that <see cref="RunAllOptions.Folders"/> limits the checks of files to. The owner of a test
/// names folders, such as <c>src/Billing/</c>, because the repository is large, or because other teams work in the rest
/// of it. Two kinds of files belong to the part:
/// <list type="bullet">
/// <item>every file in a named folder, at any depth;</item>
/// <item>every file directly in a folder above one, here in <c>src/</c> and in the root, such as
/// <c>Directory.Packages.props</c>. Whoever works in the named folder edits these too.</item>
/// </list>
/// Nothing else is read from the disk.
/// </summary>
internal sealed class CheckedFolders
{
    /// <summary>The whole repository, which is what a check looks at when no folder is named.</summary>
    public static readonly CheckedFolders Everything = new();

    private readonly GitPathComparer _names;

    /// <summary>The named folders, without those that are in another one.</summary>
    private readonly GitPath[] _named;

    /// <summary>The folders above the named ones, and the root, which is empty.</summary>
    private readonly GitPath[] _above;

    private CheckedFolders()
    {
        _names = GitPathComparer.ByCase;
        _named = [new GitPath(string.Empty)];
        _above = [];
        Named = [];
        ToWalk = [];
    }

    private CheckedFolders(
        string workingFolder,
        GitPathComparer names,
        IReadOnlyList<GitPath> named,
        IEnumerable<GitPath> trackedPaths)
    {
        _names = names;
        Named = named;
        _named = [.. named.Where(folder => !named.Any(other => other != folder && names.IsIn(folder, other)))];
        _above =
        [
            new GitPath(string.Empty),
            .. _named.SelectMany(static folder => folder.Parent.FolderPaths())
                .Select(static path => new GitPath(path.ToString()))
                .Distinct(names),
        ];
        ToWalk =
        [
            .. _named,
            .. _above.SelectMany(folder => FilesOnDisk(folder, workingFolder))
                .Concat(trackedPaths.Where(IsDirectlyAbove))
                .Distinct(),
        ];
    }

    /// <summary>
    /// The folders as the owner of the test wrote them, each with a slash at its end, and each once. None when the
    /// checks look at everything.
    /// </summary>
    public IReadOnlyList<GitPath> Named { get; }

    /// <summary>
    /// What the walk looks at: the named folders, and each file directly in a folder above, on disk or in the index.
    /// None means everything.
    /// </summary>
    public IReadOnlyList<GitPath> ToWalk { get; }

    /// <summary>
    /// The named folders and those above them, without the root. When a rule ignores one of them, it ignores all files
    /// in it.
    /// </summary>
    public IEnumerable<GitPath> OnTheWay => _above.Concat(_named).Where(static folder => folder.Length > 0);

    /// <summary>Takes the folders of the option, and makes sure that the repository has each of them.</summary>
    /// <param name="repository">The repository the check has open.</param>
    /// <param name="folders">What <see cref="RunAllOptions.Folders"/> holds.</param>
    /// <param name="trackedPaths">
    /// Every path in the index, a submodule with a slash at its end. A folder that somebody deleted from disk is still
    /// there, and its files are what a check has to report.
    /// </param>
    /// <exception cref="ArgumentException">
    /// A folder is neither on disk nor in the index. With a typing mistake in its name the checks would look at
    /// nothing, and pass.
    /// </exception>
    public static CheckedFolders Find(
        Repository repository,
        IEnumerable<string> folders,
        IReadOnlyList<GitPath> trackedPaths)
    {
        var workingFolder = repository.Info.WorkingDirectory;
        var names = GitPathComparer.For(repository);
        GitPath[] named =
        [
            .. folders.Select(static folder => new GitPath(folder.EndsWith('/') ? folder : $"{folder}/")).Distinct(names),
        ];
        foreach (var folder in named)
        {
            if (!trackedPaths.Any(path => names.IsIn(path, folder)) && !IsOnDisk(folder, workingFolder, names))
            {
                throw new ArgumentException(
                    $"{nameof(RunAllOptions.Folders)} names \"{folder}\", and the repository has no such folder. Write "
                    + "the path from the root of the repository, with a / between the names, such as src/Billing/.",
                    nameof(folders));
            }
        }

        return new CheckedFolders(workingFolder, names, named, trackedPaths);
    }

    /// <summary>Whether the checks look at <paramref name="path"/>.</summary>
    /// <param name="path">A file, or a submodule with a slash at its end.</param>
    public bool Contains(GitPath path)
    {
        return Array.Exists(_named, folder => _names.IsIn(path, folder)) || IsDirectlyAbove(path);
    }

    /// <summary>
    /// What the checks look at in <paramref name="path"/>: the path itself, or only the named folders and the files in
    /// it that are part of <see cref="ToWalk"/>, or nothing.
    /// </summary>
    /// <param name="path">A file or a folder.</param>
    public IEnumerable<GitPath> Within(GitPath path)
    {
        return Contains(path) ? [path] : ToWalk.Where(part => path.IsFolder && _names.IsIn(part, path));
    }

    /// <summary>Whether <paramref name="path"/> is a file directly in a folder above a named one.</summary>
    private bool IsDirectlyAbove(GitPath path)
    {
        // Such a folder itself is not one, or a "!" rule that brings it back would bring back all that is in it.
        return !path.IsFolder && Array.Exists(
            _above,
            folder => _names.IsIn(path, folder) && !path.AsSpan()[folder.Length..].Contains('/'));
    }

    /// <summary>The files directly in <paramref name="folder"/>. To Git, a link to a folder is a file.</summary>
    private static IEnumerable<GitPath> FilesOnDisk(GitPath folder, string workingFolder)
    {
        var onDisk = new DirectoryInfo(Path.Combine(workingFolder, folder.Value));
        return onDisk.Exists
            ? onDisk.EnumerateFileSystemInfos()
                .Where(static entry => entry is not DirectoryInfo || entry.LinkTarget is not null)
                .Select(entry => new GitPath(folder.Value + entry.Name))
            : [];
    }

    /// <summary>
    /// Whether the repository has the folder on disk. Each name on the way has to be in the list of the folder above it,
    /// because the disk alone says yes too often: on Windows <c>src\Billing</c> and <c>src/Billing./</c> are that folder
    /// too, and Git knows neither.
    /// </summary>
    private static bool IsOnDisk(GitPath folder, string workingFolder, GitPathComparer names)
    {
        DirectoryInfo? found = null;
        foreach (var name in folder.WithoutSlash.Value.Split('/').Select(static name => new GitPath(name)))
        {
            // The files of a repository inside this one are its own, so Git does not look into its folders.
            if (found is not null && Path.Exists(Path.Combine(found.FullName, ".git")))
            {
                return false;
            }

            found = (found ?? new DirectoryInfo(workingFolder)).EnumerateDirectories()
                .FirstOrDefault(entry => names.Equals(new GitPath(entry.Name), name) && entry.LinkTarget is null);
            if (found is null)
            {
                return false;
            }
        }

        return true;
    }
}
