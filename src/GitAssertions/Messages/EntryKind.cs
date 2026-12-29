namespace GitAssertions.Messages;

/// <summary>
/// What happened to a file that the message of a failing check lists (<see cref="FailureEntry"/>). A check picks the
/// kind, and may choose its advice by it. <see cref="FailureMessage"/> prints it in words: <c>modified: readme.txt</c>.
/// </summary>
internal enum EntryKind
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
