using GitAssertions.IgnoreRules;

using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// The files that Git neither tracks nor ignores. libgit2 has listed them in <see cref="WorkingTreeWalk"/>, but it
/// ignores some files that Git does not, because it drops some of the <c>!</c> rules that bring a file back
/// (<see cref="DroppedIgnoreRules"/>). So what a <c>!</c> rule may bring back is asked about again here, with the
/// dropped rules in the memory of the open repository.
/// </summary>
/// <remarks>
/// Workaround (LibGit2_ListsFileInIgnoredFolder): libgit2 also lists files that Git ignores, when a <c>!</c> rule matches
/// them and their folder is ignored. Once it does not, delete the filter by <see cref="IgnoredFolders.TopmostAbove"/> in
/// <see cref="Find"/>.
/// </remarks>
internal sealed class UntrackedFiles
{
    private UntrackedFiles(IReadOnlyList<GitPath> files, IReadOnlyList<GitPath> newIgnoreFiles)
    {
        Files = files;
        NewIgnoreFiles = newIgnoreFiles;
    }

    /// <summary>
    /// The files. A repository inside the working tree that is not a submodule is one entry with a trailing slash,
    /// <c>lib/</c>. The files in it are its own.
    /// </summary>
    public IReadOnlyList<GitPath> Files { get; }

    /// <summary>
    /// The <c>.gitignore</c> files that are not in the index. Ignored ones too, because Git reads their rules all the
    /// same. Those in an ignored folder can be missing, and so can the one in the root, when a rule such as <c>*</c>
    /// ignores it.
    /// </summary>
    public IReadOnlyList<GitPath> NewIgnoreFiles { get; }

    /// <summary>Corrects the answer of libgit2. It leaves no rule in the memory of the repository.</summary>
    /// <param name="repository">The repository the check has open.</param>
    /// <param name="walk">What libgit2 found in it, with no rule in memory.</param>
    /// <param name="trackedPaths">Every path in the index, in its order.</param>
    /// <param name="rules">The rules that libgit2 drops or misreads.</param>
    /// <param name="folders">What the walk was limited to.</param>
    public static UntrackedFiles Find(
        Repository repository,
        WorkingTreeWalk walk,
        IReadOnlyList<GitPath> trackedPaths,
        DroppedIgnoreRules rules,
        CheckedFolders folders)
    {
        repository.Ignore.ResetAllTemporaryRules();

        // With a misread rule libgit2 can ignore too little, so nothing in its answer is sure. Without one it can only
        // ignore too much, and it is enough to ask about what it ignored.
        if (rules.HasMisreadRule)
        {
            rules.GiveBack(repository);
            walk = walk.LookAgain(folders.ToWalk);
        }

        var ignoredFolders = new IgnoredFolders(repository);
        GitPath[] broughtBack = rules.HasMisreadRule || !rules.HasNegatedRule
            ? []
            : [.. BroughtBack(repository, walk, ignoredFolders, trackedPaths, rules, folders)
                .SelectMany(folders.Within)];
        var walkThere = broughtBack.Length == 0 ? null : walk.LookAgain(broughtBack);

        // libgit2 walks into an ignored folder that holds a tracked file, and takes what a "!" rule matches there for
        // untracked. In Git the ignored folder decides. If it came back, the second look has its files.
        GitPath[] files =
        [
            .. walk.Untracked.Where(path => ignoredFolders.TopmostAbove(path) is null)
                .Concat(walkThere?.Untracked ?? [])
                .Distinct(),
        ];
        var newIgnoreFiles = new[] { walk, walkThere }
            .OfType<WorkingTreeWalk>()
            .SelectMany(static found => found.Untracked.Concat(found.Ignored))
            .Where(static path => Path.GetFileName(path.AsSpan())
                .Equals(IgnoreFiles.FileName, StringComparison.OrdinalIgnoreCase));

        repository.Ignore.ResetAllTemporaryRules();
        return new UntrackedFiles(files, [.. newIgnoreFiles]);
    }

    /// <summary>
    /// The files and folders that libgit2 took for ignored in <paramref name="walk"/>, although a <c>!</c> rule brings
    /// them back. If there may be some, it gives the rules back to <paramref name="repository"/>, and they stay there. Go
    /// through the result before the rules are reset.
    /// </summary>
    private static IEnumerable<GitPath> BroughtBack(
        Repository repository,
        WorkingTreeWalk walk,
        IgnoredFolders ignoredFolders,
        IReadOnlyList<GitPath> trackedPaths,
        DroppedIgnoreRules rules,
        CheckedFolders folders)
    {
        // The walk lists nothing that is ignored in two kinds of ignored folders: one that holds a tracked file, and the
        // root, when a rule such as "*" matches it. A limited walk does not list a folder above the named ones either.
        // So their names are looked at too.
        var inRoot = new DirectoryInfo(repository.Info.WorkingDirectory).EnumerateFileSystemInfos()
            .Select(static entry => new GitPath(entry is DirectoryInfo ? $"{entry.Name}/" : entry.Name));
        GitPath[] mayComeBack =
        [
            .. walk.Ignored.Where(path => rules.MayBringBack(path.AsSpan())),
            .. inRoot.Concat(folders.OnTheWay)
                .Where(path => rules.MayBringBack(path.AsSpan()) && ignoredFolders.IsIgnored(path)),
            .. TrackedFoldersThatMayComeBack(trackedPaths, rules).Where(ignoredFolders.IsIgnored),
        ];
        if (mayComeBack.Length == 0)
        {
            return [];
        }

        // Rules in memory make every question to libgit2 dearer, and they beat a new .gitignore that decides otherwise.
        // So they come in only now. The answers change with them, so the list above is complete by now, and this needs an
        // instance of its own.
        rules.GiveBack(repository);
        var stillIgnored = new IgnoredFolders(repository);
        return mayComeBack.Distinct().Where(path => !stillIgnored.IsIgnored(path));
    }

    /// <summary>The folders that hold a tracked file, at any depth, and have the name of a <c>!</c> rule.</summary>
    private static List<GitPath> TrackedFoldersThatMayComeBack(
        IReadOnlyList<GitPath> trackedPaths,
        DroppedIgnoreRules rules)
    {
        List<GitPath> folders = [];
        var previous = string.Empty;
        foreach (var path in trackedPaths)
        {
            // The index is sorted, so a folder that the path before it is in too has had its turn.
            var text = path.AsSpan();
            for (var index = text.CommonPrefixLength(previous); index < text.Length; index++)
            {
                if (text[index] == '/' && rules.MayBringBack(text[..(index + 1)]))
                {
                    folders.Add(new GitPath(text[..(index + 1)].ToString()));
                }
            }

            previous = path.Value;
        }

        return folders;
    }
}
