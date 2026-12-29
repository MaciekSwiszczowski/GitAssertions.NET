namespace GitAssertions.Findings;

/// <summary>
/// What happened to the file of a <see cref="Finding"/>. A check picks the kind, and may choose its advice by it. The
/// message of the failing check prints it in words, in front of the path: <c>modified: readme.txt</c>.
/// </summary>
internal enum FindingKind
{
    Modified,

    Deleted,

    Conflicted,

    /// <summary>
    /// A file recorded with <c>git add -N</c>, which Git holds with no content: <c>git status</c> prints it as
    /// <c> A</c> and lists it as <c>new file</c>.
    /// </summary>
    IntentToAdd,
}
