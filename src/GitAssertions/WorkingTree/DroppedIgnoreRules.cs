using System.Text;

using LibGit2Sharp;

namespace GitAssertions.WorkingTree;

/// <summary>
/// Gives back the <c>!</c> rules that libgit2 drops. libgit2 is the C library that reads the repository for the checks.
/// A <c>!</c> rule in a <c>.gitignore</c> file takes something back from an earlier rule: with <c>[Bb]in/</c> and
/// <c>!/tools/bin/</c>, Git ignores every <c>bin</c> folder but <c>tools/bin/</c>.
/// <para>
/// libgit2 throws a <c>!</c> rule without a wildcard away when it finds no earlier rule in the same file that it
/// negates, and it overlooks many: with the two rules above it still ignores <c>tools/bin/</c>. A check would then
/// report the tracked files in that folder, and miss the untracked ones.
/// </para>
/// <para>
/// Only <c>.gitignore</c> files get their rules back. A rule dropped from <c>.git/info/exclude</c>, or from the file
/// <c>core.excludesFile</c> names, stays dropped.
/// </para>
/// <para>
/// Delete this class, and keep its tests, once LibGit2Sharp ships a libgit2 without the error:
/// https://github.com/libgit2/libgit2/issues/7284.
/// </para>
/// </summary>
internal static class DroppedIgnoreRules
{
    // Known gap on Windows, not fixed: Git also reads a file named ".GitIgnore" there, and this class does not.
    private const string FileName = ".gitignore";

    /// <summary>The characters with a meaning of their own in a rule, which a folder's name can hold too.</summary>
    private const string SpecialCharacters = @"\*?[";

    /// <summary>
    /// Adds every rule again, from the first <c>!</c> rule on, in the memory of the open <paramref name="repository"/>
    /// only. The dropped rules alone are not enough: a rule in memory beats every file, so a later or deeper rule that
    /// ignores the path again would lose. The rules before the first <c>!</c> need nothing, because libgit2 asks the
    /// files when no rule in memory matches.
    /// </summary>
    /// <param name="repository">
    /// The repository the check has open. The rules stay until it is closed, or until somebody resets them, as
    /// <see cref="GitAssert.RunAll()"/> does after each check.
    /// </param>
    /// <param name="trackedPaths">
    /// Every path in the index, which names the <c>.gitignore</c> files without a walk through the working tree. So a
    /// <c>.gitignore</c> that is not in the index yet gets no dropped rule back.
    /// </param>
    /// <returns>
    /// Tells whether a rule given back may bring a path back, by the last name in it: <c>!/tools/bin/</c> matches
    /// nothing that is not called <c>bin</c>. It can say yes too often, but never no by mistake. So a caller with
    /// thousands of ignored paths asks libgit2, which takes about 0.15 ms each time, only about a few.
    /// </returns>
    public static Func<string, bool> GiveBack(Repository repository, IEnumerable<string> trackedPaths)
    {
        // The last match wins, and in Git a deeper file wins over the ones above it, so the root file goes first. The
        // folders are sorted, not the paths: "src/(app)/.gitignore" sorts before "src/.gitignore".
        // Known defect on Windows, not fixed: when the index spells one folder both "src/" and "Src/", "Src/sub/" sorts
        // before its parent "src/", because capital letters sort first, and the parent's rules win.
        var folders = trackedPaths
            .Where(static path => Path.GetFileName(path.AsSpan()) is FileName)
            .Select(static path => path[..^FileName.Length])
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);

        var root = repository.Info.WorkingDirectory;
        List<string> rules = [];
        foreach (var folder in folders)
        {
            var place = $"/{Escape(folder)}";
            foreach (var line in ReadLines(Path.Combine(root, folder, FileName)))
            {
                AddRule(rules, place, line);
            }
        }

        if (rules.Count > 0)
        {
            repository.Ignore.AddTemporaryRules(rules);
        }

        // A wildcard in a name needs no care, because libgit2 drops no rule that has one.
        var names = rules
            .Where(static rule => rule.StartsWith('!'))
            .Select(LastName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return path => names.Contains(LastName(path));
    }

    /// <summary>
    /// The last name in a rule or a path, without what a rule may write differently: the backslashes that make a
    /// character plain, and the spaces at the end.
    /// </summary>
    private static string LastName(string ruleOrPath)
    {
        var trimmed = ruleOrPath.TrimEnd(' ', '/');
        return trimmed[(trimmed.LastIndexOf('/') + 1)..].Replace(@"\", string.Empty, StringComparison.Ordinal);
    }

    /// <summary>
    /// Adds the rule in <paramref name="line"/>, written for the root of the repository, unless it is a comment,
    /// matches nothing, or stands before the first <c>!</c> rule.
    /// </summary>
    /// <param name="rules">The rules so far, empty until the first <c>!</c> rule.</param>
    /// <param name="place">
    /// The folder of the <c>.gitignore</c>, from the root and escaped: <c>/</c> or <c>/src/</c>.
    /// </param>
    /// <param name="line">The line as the file has it.</param>
    private static void AddRule(List<string> rules, string place, string line)
    {
        // Never trim the start of the line. To Git a space or a tab there is part of the name, so " !/tools/bin/" is no
        // "!" rule, and bringing the folder back would hide that Git still ignores it.
        var negated = line.StartsWith('!');
        if (line.StartsWith('#') || (rules.Count == 0 && !negated))
        {
            return;
        }

        // A file saved as UTF-16 has a NUL in every line. Git reads no rule from it, and in memory a NUL would end the
        // rules of every file after this one.
        if (line.Contains('\0'))
        {
            return;
        }

        // Git leaves out the spaces at the end. So does libgit2, which also knows when a backslash keeps one, so only
        // the tests below look at the name without them.
        var rule = negated ? line[1..] : line;
        var name = rule.TrimEnd(' ');
        if (name is "" or "/")
        {
            return;
        }

        // A slash before the end ties a rule to the folder of its file. Without one, it matches at any depth below it.
        var isTied = name.AsSpan(0, name.Length - 1).Contains('/');
        rule = isTied ? $"{place}{(rule.StartsWith('/') ? rule[1..] : rule)}" : $"{place}**/{rule}";

        // libgit2 keeps a "!" rule that negates the rule right before it. That one decides nothing, because the last
        // match wins and both match the same paths.
        rules.Add(rule);
        if (negated)
        {
            rules.Add($"!{rule}");
        }
    }

    /// <summary>
    /// The lines of a <c>.gitignore</c> as Git splits them. None when the file cannot be read, such as one deleted from
    /// the working tree: Git and libgit2 take no rule from it either, and go on.
    /// </summary>
    private static IEnumerable<string> ReadLines(string path)
    {
        try
        {
            // Not File.ReadLines, which recognizes UTF-16, and would find rules where Git finds none.
            return Encoding.UTF8.GetString(File.ReadAllBytes(path))
                .TrimStart('\uFEFF')
                .Split(LineBreak.Lf)
                .Select(static line => line.EndsWith(LineBreak.Cr, StringComparison.Ordinal) ? line[..^1] : line);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>
    /// The folder's name as a rule that matches only that name: <c>app/[id]/</c> gives <c>app/\[id]/</c>.
    /// </summary>
    private static string Escape(string folder)
    {
        return string.Concat(folder.Select(static character =>
            SpecialCharacters.Contains(character, StringComparison.Ordinal) ? $@"\{character}" : $"{character}"));
    }
}
