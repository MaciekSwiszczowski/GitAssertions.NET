# Prototype code of the review, 2026-12-25

This code belongs to the [review](review-2026-12-25.md). It gives back the `!` rules that libgit2 drops (T9.22), answers two checks with one walk (T11.4), and tests both against git. The classes agree with git on 12 popular repositories and on 15,000 random rule sets, most of them on Linux, where git starts faster. They need only LibGit2Sharp 0.32.0.

Two cases are not covered. A dropped rule in `.git/info/exclude` or in the user's global ignore file stays dropped. A new `.gitignore` counts only once it is added, and until then NoUntrackedFiles reports that file itself.

## T9.22: give dropped `!` rules back

Adding back only the dropped rules is not enough. A rule in memory beats every file, so a later or deeper rule that ignores the path again would lose. That is why every rule after the first dropped one follows it, in git's order.

```csharp
using System.IO.Enumeration;

using LibGit2Sharp;

/// <summary>
/// libgit2 drops a "!" rule without a wildcard when it finds no earlier rule in the same file that the rule
/// negates, and it overlooks rules such as "[Bb]in/". Find returns every rule from the first dropped one on, in
/// git's order of precedence, to be added in memory. The rules before it need nothing: libgit2 asks the files
/// when no rule in memory matches.
/// </summary>
internal static class DroppedRules
{
    internal static string[] Find(Repository repository, IEnumerable<string> tracked)
    {
        // The root file comes first, because a deeper file wins over a shallower one ("" < "a/" < "a/b/").
        IEnumerable<string> folders = tracked
            .Where(static path => Path.GetFileName(path) == ".gitignore")
            .Select(static path => path[..^".gitignore".Length])
            .Distinct()
            .Order(StringComparer.Ordinal);
        bool ignoreCase = repository.Config.GetValueOrDefault("core.ignorecase", false);
        List<string> found = [];
        foreach (string folder in folders)
        {
            string file = Path.Combine(repository.Info.WorkingDirectory, folder, ".gitignore");
            List<string> earlier = [];   // this file's rules so far, without "!" ones; "/" marks an anchored one
            foreach (string line in File.Exists(file) ? File.ReadLines(file) : [])
            {
                string rule = TrimSpaces(line);
                if (rule.Length == 0 || rule[0] == '#')
                {
                    continue;
                }

                bool negated = rule[0] == '!';
                string name = negated ? rule[1..] : rule;
                string end = name.EndsWith('/') ? "/" : "";
                name = name[..^end.Length];
                bool anchored = name.Contains('/');
                name = name.StartsWith('/') ? name[1..] : name;
                if (name.Length == 0)
                {
                    continue;   // "/" and "!" match nothing
                }

                bool plain = negated && name.AsSpan().IndexOfAny("*?[") < 0;
                if (found.Count > 0 || (plain && !earlier.Exists(other => Keeps(other, name, ignoreCase))))
                {
                    string place = anchored ? $"/{Escape(folder)}"
                        : folder.Length == 0 ? "" : $"/{Escape(folder)}**/";
                    string kept = plain ? WithWildcard(name, ignoreCase) : name;
                    found.Add($"{(negated ? "!" : "")}{place}{kept}{end}");
                }

                if (!negated)
                {
                    earlier.Add(anchored ? $"/{name}" : name);
                }
            }
        }

        return [.. found];
    }

    /// <summary>
    /// Whether an earlier rule surely makes libgit2 keep "!name". Only simple cases are recognised: a wrong "no"
    /// costs a little time, a wrong "yes" would leave the rule dropped.
    /// </summary>
    private static bool Keeps(string rule, string name, bool ignoreCase)
    {
        if (rule.AsSpan().IndexOfAny("[\\") >= 0 || rule.Contains("**"))
        {
            return false;
        }

        bool Matches(string rule, string name) => FileSystemName.MatchesSimpleExpression(rule, name, ignoreCase);
        if (rule[0] != '/')
        {
            bool plain = rule.AsSpan().IndexOfAny("*?") < 0;
            return Matches(rule, name) || (plain && Matches($"*/{rule}", name));
        }

        string[] rules = rule[1..].Split('/'), names = name.Split('/');
        return rules.Length == names.Length && rules.Zip(names).All(pair => Matches(pair.First, pair.Second));
    }

    /// <summary>The name with one letter in brackets, "bi[n]": libgit2 never drops a rule with a wildcard.</summary>
    private static string WithWildcard(string name, bool ignoreCase)
    {
        for (int i = name.Length - 1; i >= 0; i--)
        {
            char c = name[i];
            if (char.IsAsciiLetterOrDigit(c) && (i == 0 || name[i - 1] != '\\'))
            {
                // Without case, libgit2 lowers the path but not a capital in brackets, so both are named.
                string letter = ignoreCase && char.IsAsciiLetter(c)
                    ? $"{char.ToLowerInvariant(c)}{char.ToUpperInvariant(c)}"
                    : $"{c}";
                return $"{name[..i]}[{letter}]{name[(i + 1)..]}";
            }
        }

        return name;
    }

    /// <summary>Git drops spaces at the end of a rule, unless a backslash stands before them.</summary>
    private static string TrimSpaces(string line)
    {
        int end = line.Length;
        while (end > 0 && line[end - 1] == ' ' && (end < 2 || line[end - 2] != '\\'))
        {
            end--;
        }

        return line[..end];
    }

    private static string Escape(string folder) =>
        string.Concat(folder.Select(static c => "*?[]\\".Contains(c) ? $"\\{c}" : $"{c}"));
}
```

`Keeps` only saves time, about 7 ms on this repository. Without it the class is 25 lines shorter and gives the same answers. If it stays, test it on its own against libgit2: whenever it says yes, `Ignore.IsPathIgnored` must show that the `!` rule works.

## T11.4: one walk for two checks

```csharp
using LibGit2Sharp;

/// <summary>Answers NoUntrackedFiles and NoTrackedIgnoredFiles with one walk that reads no file contents.</summary>
internal static class OneWalk
{
    internal static (string[] Untracked, string[] TrackedIgnored) Run(Repository repository)
    {
        // A submodule is written as the walk shows it, as a folder: "lib/".
        string[] tracked = [.. repository.Index
            .Select(static entry => entry.Mode == Mode.GitLink ? $"{entry.Path}/" : entry.Path)];
        string[] rules = DroppedRules.Find(repository, tracked);

        // An index file that does not exist reads as empty, and nothing creates it.
        string noIndex = Path.Combine(repository.Info.Path, "no-such-index");
        RepositoryOptions options = new() { IndexPath = noIndex };
        using Repository empty = new(repository.Info.WorkingDirectory, options);
        repository.Ignore.AddTemporaryRules(rules);
        empty.Ignore.AddTemporaryRules(rules);

        // With nothing tracked, every file on disk is untracked or ignored, so one walk sorts them all.
        ILookup<bool, string> onDisk = empty
            .RetrieveStatus(new StatusOptions
            {
                Show = StatusShowOption.WorkDirOnly,
                IncludeUntracked = true,
                RecurseUntrackedDirs = true,
                IncludeIgnored = true,
                RecurseIgnoredDirs = false,   // an ignored folder stays one entry: "node_modules/"
            })
            .ToLookup(
                static entry => entry.State.HasFlag(FileStatus.Ignored),
                static entry => entry.FilePath);
        HashSet<string> visible = [.. onDisk[false]];
        HashSet<string> ignored = [.. onDisk[true]];

        // Taking the tracked files out of the visible ones leaves the untracked.
        HashSet<string> trackedIgnored = [];
        foreach (string file in tracked)
        {
            // libgit2 is asked only about a path the walk did not see, such as a deleted file.
            if (!visible.Remove(file)
                && (Steps(file).Any(ignored.Contains) || Steps(file).Any(repository.Ignore.IsPathIgnored)))
            {
                _ = trackedIgnored.Add(file);
            }
        }

        return ([.. visible], [.. trackedIgnored]);
    }

    /// <summary>
    /// "a/b/c.txt" gives "a/", "a/b/" and "a/b/c.txt": an ignored folder decides for everything in it.
    /// </summary>
    private static IEnumerable<string> Steps(string file)
    {
        for (int slash = file.IndexOf('/'); slash >= 0; slash = file.IndexOf('/', slash + 1))
        {
            yield return file[..(slash + 1)];
        }

        yield return file;
    }
}
```

## T9.29: ignored junctions on Windows

An ignored junction does not belong in the answer of NoUntrackedFiles. .NET has no property that names a junction, so this code looks at the target. For a junction it is always an absolute path, for a symbolic link seldom.

```csharp
string[] untracked = [.. OneWalk.Run(repository).Untracked.Where(path => !IsIgnoredJunction(repository, path))];

// Git for Windows takes a junction for a folder. libgit2 takes it for a file, so a rule such as "node_modules/" misses it.
// .NET has no property that names a junction. Its target is always an absolute path, which is rare for a symbolic link.
static bool IsIgnoredJunction(Repository repository, string path)
{
    DirectoryInfo folder = new(Path.Combine(repository.Info.WorkingDirectory, path));
    return OperatingSystem.IsWindows() && folder.Exists && Path.IsPathRooted(folder.LinkTarget)
        && repository.Ignore.IsPathIgnored($"{path}/");
}
```

It gave git's answer in nine of ten small repositories. The tenth holds a symbolic link with an absolute target, which git reports under the rule `link/` and this code does not.

## The random test

Each case aims all its rules at one path, because rules chosen independently rarely meet. Run it with a new, empty folder:

```csharp
RandomRules.Run(folder, 61, TimeSpan.FromSeconds(50), static path =>
{
    using Repository repository = new(path);
    return OneWalk.Run(repository);
});
```

The class itself:

```csharp
using System.Diagnostics;

/// <summary>
/// Random ignore rules over a fixed tree of tracked, untracked and deleted files. Git's answers are the expected ones.
/// </summary>
internal static class RandomRules
{
    private static readonly string[] s_folders =
        ["", "bin/", "src/", "src/bin/", "src/keep/", "src/bin/keep/", "tools/", "tools/BIN/", "tools/BIN/sub/", "lib/"];
    private static readonly string[] s_files = ["a.txt", "keep.log", "README"];
    private static readonly string[] s_ruleFolders = ["", "src/", "src/bin/", "tools/"];

    /// <summary>
    /// Prints each set of rules for which <paramref name="check"/> disagrees with git. A seed gives the same sets again.
    /// </summary>
    internal static void Run(
        string root, int seed, TimeSpan time, Func<string, (string[] Untracked, string[] TrackedIgnored)> check)
    {
        Create(root);
        Random random = new(seed);
        int cases = 0, wrong = 0;
        for (long start = Stopwatch.GetTimestamp(); Stopwatch.GetElapsedTime(start) < time; cases++)
        {
            string target = s_folders[random.Next(1, s_folders.Length)] + s_files[random.Next(s_files.Length)];
            List<string> shown = [];
            foreach (string folder in s_ruleFolders)
            {
                string below = target.StartsWith(folder) ? target[folder.Length..] : target;
                string[] rules = [.. Enumerable.Range(0, random.Next(0, 4)).Select(_ => Rule(random, below))];
                File.WriteAllLines($"{root}/{folder}.gitignore", rules);
                shown.Add($"  {folder}.gitignore: {string.Join("  ", rules)}");
            }

            (string[] untracked, string[] trackedIgnored) = check(root);
            if (Differs(untracked, Git(root, "ls-files -o --exclude-standard"))
                || Differs(trackedIgnored, Git(root, "ls-files -i -c --exclude-standard")))
            {
                wrong++;
                Console.WriteLine($"case {cases}:{string.Concat(shown)}");
            }
        }

        Console.WriteLine($"seed {seed}: {wrong} of {cases} cases differ from git");
    }

    /// <summary>
    /// A rule cut from the path all rules of a case aim at, so that they meet: "src/bin/", "bin", "!/src/b*".
    /// </summary>
    private static string Rule(Random random, string target)
    {
        string[] parts = target.Split('/', StringSplitOptions.RemoveEmptyEntries);
        int end = random.Next(1, parts.Length + 1);
        int start = random.Next(2) == 0 ? 0 : end - 1;   // the last part alone matches at any depth
        string rule = string.Join('/', parts[start..end].Select(part => Vary(random, part)));
        string bang = random.Next(5) < 2 ? "!" : "";
        string first = random.Next(4) == 0 ? "/" : "";
        string last = random.Next(2) == 0 ? "/" : "";
        return $"{bang}{first}{rule}{last}";
    }

    private static string Vary(Random random, string part) => random.Next(12) switch
    {
        0 or 1 => $"[{char.ToUpperInvariant(part[0])}{char.ToLowerInvariant(part[0])}]{part[1..]}",
        2 or 3 => $"{part[0]}*",
        4 => $"*{part[1..]}",
        5 => "*",
        6 => "**",
        7 => part.ToUpperInvariant(),
        _ => part,
    };

    private static void Create(string root)
    {
        foreach (string folder in s_folders)
        {
            _ = Directory.CreateDirectory($"{root}/{folder}");
            foreach (string file in s_files)
            {
                File.WriteAllText($"{root}/{folder}{file}", "content");
            }
        }

        foreach (string folder in s_ruleFolders)
        {
            File.WriteAllText($"{root}/{folder}.gitignore", "");
        }

        _ = Git(root, "init -q");
        _ = Git(root, "add -A -f");
        _ = Git(root, "rm -r -q --cached src/bin/keep tools/BIN/sub src/keep.log bin/README lib/a.txt");   // untracked
        File.Delete($"{root}/src/keep/README");
        File.Delete($"{root}/lib/keep.log");
    }

    private static bool Differs(string[] actual, List<string> expected) => !actual.ToHashSet().SetEquals(expected);

    private static List<string> Git(string root, string arguments)
    {
        ProcessStartInfo start = new("git", arguments) { WorkingDirectory = root, RedirectStandardOutput = true };
        using Process git = Process.Start(start)!;
        List<string> lines = [];
        while (git.StandardOutput.ReadLine() is { } line)
        {
            lines.Add(line);
        }

        git.WaitForExit();
        return git.ExitCode == 0 ? lines : throw new InvalidOperationException($"git {arguments}: {git.ExitCode}");
    }
}
```
