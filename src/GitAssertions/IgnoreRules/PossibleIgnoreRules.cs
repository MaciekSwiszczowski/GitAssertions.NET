using LibGit2Sharp;

namespace GitAssertions.IgnoreRules;

/// <summary>
/// Tells which tracked files no ignore rule can match, by comparing names, without libgit2 and without the disk.
/// <see cref="GitAssert.NoTrackedIgnoredFiles"/> needs an answer for every tracked file, and libgit2 takes about 0.15
/// ms for each. In a healthy repository this class leaves none to ask about.
/// <para>
/// Only its no counts. A yes means that somebody has to ask libgit2, which knows every detail of the rules. A wrong no
/// would hide an ignored file, so whatever this class does not know for sure is a yes.
/// </para>
/// <para>
/// Workaround for speed (CheckBenchmarks.NoTrackedIgnoredFiles): once libgit2 answers fast enough about every tracked
/// file, delete this class, <see cref="SplitIgnoreRule"/>, <see cref="IgnoreRulePart"/> and
/// <see cref="OutsideIgnoreFiles"/>.
/// </para>
/// </summary>
/// <remarks>
/// It goes down the folders of a path as Git does. For each one it keeps the rules that can still match something
/// below, the weakest first: the global file, <c>.git/info/exclude</c>, and the <c>.gitignore</c> files from the root
/// down. The last one that matches decides. Nothing below an ignored folder comes back.
/// </remarks>
internal sealed class PossibleIgnoreRules
{
    private readonly IgnoreFiles _files;

    /// <summary>The folders with a <c>.gitignore</c>, and the root, whether or not it has one.</summary>
    private readonly HashSet<string> _foldersWithRules;

    /// <summary>The folders that were asked about, under their paths, each with a slash at its end.</summary>
    private readonly Dictionary<string, Folder> _known = new(StringComparer.Ordinal);

    private PossibleIgnoreRules(
        IgnoreFiles files,
        HashSet<string> foldersWithRules,
        IEnumerable<IgnoreRule> outsideRules)
    {
        _files = files;
        _foldersWithRules = foldersWithRules;
        _known.Add(string.Empty, AddRulesOf(string.Empty, Folder.Empty.With(outsideRules)));
    }

    /// <summary>Reads the rules that are not in a <c>.gitignore</c>, and those of the one in the root.</summary>
    /// <param name="repository">The repository the check has open.</param>
    /// <param name="files">Reads the rules from disk.</param>
    /// <param name="paths">
    /// Paths with every <c>.gitignore</c> of the working tree among them, tracked or not, because Git reads them all.
    /// Only that of the root may be missing.
    /// </param>
    public static PossibleIgnoreRules Read(Repository repository, IgnoreFiles files, IEnumerable<GitPath> paths)
    {
        // Where case does not count, Git finds a ".GitIgnore" too, and the rules in "Src/" are those for "src/".
        var comparison = repository.Config.GetValueOrDefault("core.ignorecase", defaultValue: false)
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        var foldersWithRules = paths
            .Where(path => Path.GetFileName(path.AsSpan()).Equals(IgnoreFiles.FileName, comparison))
            .Select(static path => path.Parent.Value)
            .Append(string.Empty)
            .ToHashSet(StringComparer.FromComparison(comparison));

        // Only one of the global files is the right one, so none of them can take a file back here.
        var global = OutsideIgnoreFiles.GlobalCandidates(repository)
            .SelectMany(files.RulesIn)
            .Where(static rule => !rule.IsNegated);
        return new PossibleIgnoreRules(
            files, foldersWithRules, global.Concat(files.RulesIn(OutsideIgnoreFiles.InfoExclude(repository))));
    }

    /// <summary>
    /// Whether a rule may ignore <paramref name="path"/>, by itself or with a folder above it. When the answer is no,
    /// Git does not ignore it.
    /// </summary>
    /// <param name="path">A tracked file, or a submodule with a slash at its end, because Git takes it for a
    /// folder.</param>
    public bool MayIgnore(GitPath path)
    {
        var text = path.WithoutSlash.AsSpan();
        var nameStart = text.LastIndexOf('/') + 1;
        return At(text[..nameStart]).MayIgnore(text[nameStart..], path.IsFolder);
    }

    /// <summary>The folder at <paramref name="path"/>, which ends with a slash, or is empty for the root.</summary>
    private Folder At(ReadOnlySpan<char> path)
    {
        var known = _known.GetAlternateLookup<ReadOnlySpan<char>>();
        if (known.TryGetValue(path, out var folder))
        {
            return folder;
        }

        var nameStart = path[..^1].LastIndexOf('/') + 1;
        folder = At(path[..nameStart]).Below(path[nameStart..^1]);

        // Git reads no rules in an ignored folder.
        var key = path.ToString();
        folder = folder.IsIgnored ? folder : AddRulesOf(key, folder);
        _known.Add(key, folder);
        return folder;
    }

    private Folder AddRulesOf(string path, Folder folder)
    {
        return _foldersWithRules.Contains(path) ? folder.With(_files.RulesOf(new GitPath(path))) : folder;
    }

    /// <summary>A rule on the way down to a path, and how far it has matched.</summary>
    /// <param name="Rule">The rule.</param>
    /// <param name="Strength">Of two rules that match, the one with the higher number decides.</param>
    /// <param name="Position">Which name of the rule comes next (<see cref="SplitIgnoreRule.MatchesAt"/>).</param>
    private sealed record OpenRule(SplitIgnoreRule Rule, int Strength, int Position);

    /// <summary>One folder of the working tree, with the rules for what is in it, the weakest first.</summary>
    private sealed class Folder
    {
        public static readonly Folder Empty = new([], [], ruleCount: 0);

        private static readonly Folder Ignored = new([], [], ruleCount: 0);

        /// <summary>The rules that count at every depth. Most folders have the same ones, and share the list.</summary>
        private readonly OpenRule[] _untied;

        /// <summary>The rules that are tied to a folder, as far as they have matched the names down to this
        /// one.</summary>
        private readonly OpenRule[] _tied;

        /// <summary>How many rules were read on the way down, which is the strength of the next one.</summary>
        private readonly int _ruleCount;

        private Folder(OpenRule[] untied, OpenRule[] tied, int ruleCount)
        {
            _untied = untied;
            _tied = tied;
            _ruleCount = ruleCount;
        }

        /// <summary>Whether a rule may ignore the folder, and so everything in it.</summary>
        public bool IsIgnored => this == Ignored;

        /// <summary>The same folder with the rules of one more file, which are stronger than those before.</summary>
        public Folder With(IEnumerable<IgnoreRule> rules)
        {
            // A misread rule matches nothing in Git, whatever libgit2 takes it for.
            OpenRule[] added =
            [
                .. rules.Where(static rule => !rule.IsMisread)
                    .Select(SplitIgnoreRule.From)
                    .OfType<SplitIgnoreRule>()
                    .Select((rule, index) => new OpenRule(rule, _ruleCount + index, Position: 0)),
            ];
            return new Folder(
                [.. _untied, .. added.Where(static open => !open.Rule.IsTied)],
                [.. _tied, .. added.Where(static open => open.Rule.IsTied)],
                _ruleCount + added.Length);
        }

        /// <summary>The folder called <paramref name="name"/> in this one, without the rules of its own file.</summary>
        public Folder Below(ReadOnlySpan<char> name)
        {
            if (MayIgnore(name, isFolder: true))
            {
                return Ignored;
            }

            List<OpenRule> tied = [];
            List<int> positions = [];
            foreach (var open in _tied)
            {
                positions.Clear();
                open.Rule.AddPositionsBelow(open.Position, name, positions);
                tied.AddRange(positions.Select(position => open with { Position = position }));
            }

            return new Folder(_untied, [.. tied], _ruleCount);
        }

        /// <summary>Whether a rule may ignore the file or folder called <paramref name="name"/> in this one.</summary>
        public bool MayIgnore(ReadOnlySpan<char> name, bool isFolder)
        {
            if (IsIgnored)
            {
                return true;
            }

            var untied = StrongestMatch(_untied, name, isFolder);
            var tied = StrongestMatch(_tied, name, isFolder);
            var strongest = (tied?.Strength ?? -1) > (untied?.Strength ?? -1) ? tied : untied;
            return strongest is { Rule.IsNegated: false };
        }

        private static OpenRule? StrongestMatch(OpenRule[] rules, ReadOnlySpan<char> name, bool isFolder)
        {
            for (var index = rules.Length - 1; index >= 0; index--)
            {
                if (rules[index].Rule.MatchesAt(rules[index].Position, name, isFolder))
                {
                    return rules[index];
                }
            }

            return null;
        }
    }
}
