using GitAssertions.Messages;

namespace GitAssertions.Fixes;

/// <summary>
/// One block of the fix part of a failure message: a label line, such as <c>Fix:</c> or <c>Or ignore them:</c>, and,
/// unless the block is only a sentence, one command line under it, or a few for each entry. The command is only text:
/// whoever reads the message may run it, and the library never does. <see cref="FailureMessage"/> prints the blocks in
/// the order the check gives them.
/// </summary>
internal sealed class FixStep
{
    private readonly Func<FailureEntry, bool>? _appliesTo;

    private FixStep(
        string label,
        string? command,
        bool takesPaths,
        Func<FailureEntry, bool>? appliesTo = null,
        Func<FailureEntry, IReadOnlyList<string>>? commandsFor = null)
    {
        Label = label;
        Command = command;
        TakesPaths = takesPaths;
        _appliesTo = appliesTo;
        CommandsFor = commandsFor;
    }

    /// <summary>The line before the command, or the whole block when there is no command.</summary>
    public string Label { get; }

    /// <summary>The command, without the paths; null when the block is only a sentence.</summary>
    public string? Command { get; }

    /// <summary>True when the paths of the listed entries are appended to <see cref="Command"/>.</summary>
    public bool TakesPaths { get; }

    /// <summary>
    /// The whole command lines for one entry, for a step whose commands differ from entry to entry; null for every
    /// other step.
    /// </summary>
    public Func<FailureEntry, IReadOnlyList<string>>? CommandsFor { get; }

    /// <summary>
    /// True when the step is right for <paramref name="entry"/>, so its path goes into <see cref="Command"/>. That is
    /// every entry, unless the step was made with a filter: a command that is wrong for one kind of entry leaves those
    /// out.
    /// </summary>
    public bool AppliesTo(FailureEntry entry)
    {
        return _appliesTo is null || _appliesTo(entry);
    }

    /// <summary>
    /// True when the step is right for at least one of <paramref name="entries"/>, and always when the step was made
    /// with no filter. A step that takes no paths is left out of the message when this is false.
    /// </summary>
    public bool AppliesToAny(IEnumerable<FailureEntry> entries)
    {
        return _appliesTo is null || entries.Any(_appliesTo);
    }

    /// <summary>
    /// A command that acts on the listed entries: <paramref name="command"/>, then <c>--</c>, then their paths, so no
    /// path can be read as an option. Each path starts with <c>:/</c>, which git reads from the root of the repository:
    /// <c>WithPaths("Fix:", "git add")</c> prints <c>git add -- :/a.txt :/b.txt</c>. Not every command takes such a
    /// path: <c>git mv</c> refuses it.
    /// </summary>
    /// <param name="label">The line before the command.</param>
    /// <param name="command">The command, without the paths.</param>
    /// <param name="appliesTo">
    /// Which entries' paths the command takes; null takes every entry's. When no listed entry is taken, the whole
    /// block, label included, is left out of the message.
    /// </param>
    public static FixStep WithPaths(string label, string command, Func<FailureEntry, bool>? appliesTo = null)
    {
        return new FixStep(label, command, takesPaths: true, appliesTo);
    }

    /// <summary>
    /// Commands of their own for each listed entry, printed under one label, because one command cannot take the paths
    /// of all of them: <c>git mv</c> renames one file at a time.
    /// </summary>
    /// <param name="label">The line before the commands.</param>
    /// <param name="commandsFor">
    /// The command lines for an entry, whole and ready to print, so only with shell-safe paths; none when the step is
    /// not right for the entry. When no listed entry has any, the label is left out of the message too.
    /// </param>
    public static FixStep WithCommandsFor(string label, Func<FailureEntry, IReadOnlyList<string>> commandsFor)
    {
        return new FixStep(label, command: null, takesPaths: false, commandsFor: commandsFor);
    }

    /// <summary>A command printed as given, with no paths: <c>git commit</c>, <c>git merge --abort</c>.</summary>
    public static FixStep WithCommand(string label, string command)
    {
        return new FixStep(label, command, takesPaths: false);
    }

    /// <summary>
    /// A sentence with no command line, for two kinds of fix:
    /// <list type="bullet">
    /// <item>one that no single command does, such as
    /// <c>Or ignore them: add the paths to .gitignore.</c>;</item>
    /// <item>one that cannot be undone, such as deleting untracked files. Never give it as a command: an agent told to
    /// make the tests pass may run whichever line gets there fastest.</item>
    /// </list>
    /// </summary>
    /// <param name="text">The whole sentence.</param>
    /// <param name="appliesTo">
    /// Which entries the sentence is right for; null means every entry. When none of the entries is, the sentence is
    /// left out of the message.
    /// </param>
    public static FixStep TextOnly(string text, Func<FailureEntry, bool>? appliesTo = null)
    {
        return new FixStep(text, command: null, takesPaths: false, appliesTo);
    }
}
