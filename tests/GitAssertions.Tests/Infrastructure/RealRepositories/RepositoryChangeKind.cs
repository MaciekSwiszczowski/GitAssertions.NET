namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>What a <see cref="RepositoryChange"/> does to a clone, as a person or an agent would by hand.</summary>
internal enum RepositoryChangeKind
{
    /// <summary>Adds a line to the end of a tracked file.</summary>
    Edit,

    /// <summary>Changes the last byte of a tracked file, so its size stays the same.</summary>
    EditWithSameSize,

    /// <summary>Saves a tracked file with the bytes it has. Only its time changes, which is no change for git.</summary>
    SaveUnchanged,

    /// <summary>Saves a text file with CRLF line breaks as LF, or the other way round.</summary>
    ChangeLineBreaks,

    /// <summary>Deletes a tracked file from disk.</summary>
    Delete,

    /// <summary>Renames a tracked file on disk, and git is not told.</summary>
    Move,

    /// <summary>Renames a tracked file with <c>git mv</c>.</summary>
    GitMove,

    /// <summary>Deletes a tracked file and makes a folder of the same name, with a file in it.</summary>
    ReplaceWithFolder,

    /// <summary>Stops tracking a file with <c>git rm --cached</c>. It stays on disk.</summary>
    Untrack,

    /// <summary>Edits a tracked file and stages the edit.</summary>
    EditAndStage,

    /// <summary>Creates a file.</summary>
    Create,

    /// <summary>Creates a file and stages it with <c>git add -f</c>, which also takes an ignored one.</summary>
    CreateAndStage,

    /// <summary>Adds rules to the end of a tracked .gitignore.</summary>
    AddRules,

    /// <summary>Deletes a rule from a tracked .gitignore.</summary>
    RemoveRule,

    /// <summary>Creates a .gitignore with rules in it.</summary>
    CreateIgnoreFile,

    /// <summary>Creates a .gitignore with rules in it, and stages it.</summary>
    CreateIgnoreFileAndStage,
}
