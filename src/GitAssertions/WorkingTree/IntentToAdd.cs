using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// Recognizes a file recorded with <c>git add -N</c>, which Git calls "intent to add": the index knows the path of a
/// new file, but not yet its content. LibGit2Sharp has no flag for this state, and reports the file as an edited one.
/// https://git-scm.com/docs/git-add
/// <para>
/// <see cref="GitAssert.NoUnstagedChanges"/> has to tell the two apart. Its message says that an edit can be
/// discarded, and discarding this one would empty the file.
/// </para>
/// <para>
/// Workaround (LibGit2Sharp_HidesIntentToAdd): once LibGit2Sharp has a flag for this state, the flag replaces this class.
/// </para>
/// </summary>
internal static class IntentToAdd
{
    /// <summary>
    /// The id of a blob with no content, which is what the index holds for an intent-to-add file. Git defines it, so
    /// a read of the object database is not needed, and a large changed file is never loaded to learn its size.
    /// </summary>
    private static readonly ObjectId EmptyBlobId = new("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391");

    /// <summary>
    /// Whether <paramref name="path"/> is in that state: the index holds the empty blob, and HEAD holds no such file.
    /// The caller has already found the file changed in the working tree.
    /// <list type="bullet">
    /// <item>An empty file recorded with <c>git add -N</c> and left empty is not found: it matches the index, and no
    /// content can be lost.</item>
    /// <item>An empty file staged with a plain <c>git add</c> and written afterwards is in the same state, and gets the
    /// same answer.</item>
    /// <item>A file HEAD holds is a plain edit, even when the index holds it empty: discarding the edit brings back the
    /// staged version, and nothing stays unstaged.</item>
    /// </list>
    /// </summary>
    public static bool IsRecordedFor(Repository repository, GitPath path)
    {
        // The empty blob first: it is one comparison, and the HEAD lookup is only for the rare file that passes it.
        // The index holds the path, because the status reported it as changed in the working tree.
        return repository.Index[path.Value]?.Id == EmptyBlobId && repository.Head.Tip?[path.Value] is null;
    }
}
