using GitAssertions.Findings;

namespace GitAssertions.Fixes;

/// <summary>
/// One block of the fix part of a failure message: a label line, such as <c>Fix:</c> or <c>Or ignore them:</c>, and,
/// unless the block is only a sentence, one command line under it, or a few for each finding. The command is only text:
/// whoever reads the message may run it, and the library never does. The message holds the blocks in the order the
/// check gives them. When a check found a lot, the message lists only some of the findings, and the commands are for
/// the listed ones.
/// </summary>
internal sealed class FixStep
{
    private readonly Func<Finding, bool>? _appliesTo;

    private FixStep(
        string label,
        string? command,
        bool takesPaths,
        Func<Finding, bool>? appliesTo = null,
        Func<Finding, IReadOnlyList<string>>? commandsFor = null)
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

    /// <summary>True when the paths of the listed findings are appended to <see cref="Command"/>.</summary>
    public bool TakesPaths { get; }

    /// <summary>
    /// The whole command lines for one finding, for a step whose commands differ from finding to finding; null for
    /// every other step.
    /// </summary>
    public Func<Finding, IReadOnlyList<string>>? CommandsFor { get; }

    /// <summary>
    /// True when the step is right for <paramref name="finding"/>, so its path goes into <see cref="Command"/>. That
    /// is every finding, unless the step was made with a filter: a command that is wrong for one kind of finding leaves
    /// those out.
    /// </summary>
    public bool AppliesTo(Finding finding)
    {
        return _appliesTo is null || _appliesTo(finding);
    }

    /// <summary>
    /// True when the step is right for at least one of <paramref name="findings"/>, and always when the step was
    /// made with no filter. A step that takes no paths is left out of the message when this is false.
    /// </summary>
    public bool AppliesToAny(IEnumerable<Finding> findings)
    {
        return _appliesTo is null || findings.Any(_appliesTo);
    }

    /// <summary>
    /// A command that acts on the listed findings: <paramref name="command"/>, then <c>--</c>, then their paths, so no
    /// path can be read as an option. Each path starts with <c>:/</c>, which git reads from the root of the repository:
    /// <c>WithPaths("Fix:", "git add")</c> prints <c>git add -- :/a.txt :/b.txt</c>. Not every command takes such a
    /// path: <c>git mv</c> refuses it.
    /// </summary>
    /// <param name="label">The line before the command.</param>
    /// <param name="command">The command, without the paths.</param>
    /// <param name="appliesTo">
    /// Which findings' paths the command takes; null takes every finding's. When no listed finding is taken, the
    /// whole block, label included, is left out of the message.
    /// </param>
    public static FixStep WithPaths(string label, string command, Func<Finding, bool>? appliesTo = null)
    {
        return new FixStep(label, command, takesPaths: true, appliesTo);
    }

    /// <summary>
    /// Commands of their own for each listed finding, printed under one label, because one command cannot take the
    /// paths of all of them: <c>git mv</c> renames one file at a time.
    /// </summary>
    /// <param name="label">The line before the commands.</param>
    /// <param name="commandsFor">
    /// The command lines for a finding, whole and ready to print, so only with shell-safe paths; none when the step
    /// is not right for the finding. When no listed finding has any, the label is left out of the message too.
    /// </param>
    public static FixStep WithCommandsFor(string label, Func<Finding, IReadOnlyList<string>> commandsFor)
    {
        return new FixStep(label, command: null, takesPaths: false, commandsFor: commandsFor);
    }

    /// <summary>
    /// A command printed as given, with no paths: <c>git commit</c>, <c>git bisect reset</c>. Never one that throws work
    /// away, such as <c>git merge --abort</c>: <see cref="TextOnly"/> says that in words.
    /// </summary>
    public static FixStep WithCommand(string label, string command)
    {
        return new FixStep(label, command, takesPaths: false);
    }

    /// <summary>
    /// A sentence with no command line, for two kinds of fix:
    /// <list type="bullet">
    /// <item>one that no single command does, such as
    /// <c>Or ignore them: add the paths to .gitignore.</c>;</item>
    /// <item>one that throws work away, such as deleting untracked files or aborting a merge. Never give it as a command:
    /// an agent told to make the tests pass may run whichever line gets there fastest.</item>
    /// </list>
    /// </summary>
    /// <param name="text">The whole sentence.</param>
    /// <param name="appliesTo">
    /// Which findings the sentence is right for; null means every finding. The sentence is left out of the message
    /// when it is right for none of them.
    /// </param>
    public static FixStep TextOnly(string text, Func<Finding, bool>? appliesTo = null)
    {
        return new FixStep(text, command: null, takesPaths: false, appliesTo);
    }
}
