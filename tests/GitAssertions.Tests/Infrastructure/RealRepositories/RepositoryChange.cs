using System.Text;

namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// One change that <see cref="RealRepositoriesManualTests"/> makes in a clone. It is data: it is chosen first
/// (<see cref="RandomRepositoryChanges"/>) and made later, so a part of a list of changes can be made again to find the
/// one that matters.
/// </summary>
/// <param name="Kind">What is done.</param>
/// <param name="Path">The file it is done to, or the file that is created.</param>
/// <param name="NewPath">Where the file goes, for the two moves.</param>
/// <param name="Rules">The ignore rules that are added or removed, one on each line.</param>
/// <param name="Then">
/// A second change, which needs the first one, such as an edit of a file after it was staged. The two are one change
/// here, so that a part of a list never holds the second without the first.
/// </param>
internal sealed record RepositoryChange(
    RepositoryChangeKind Kind,
    string Path,
    string? NewPath = null,
    string? Rules = null,
    RepositoryChange? Then = null)
{
    private const byte Null = 0;

    private const byte LineFeed = 10;

    private const byte CarriageReturn = 13;

    /// <summary>
    /// Whether it can decide what the checks say about <paramref name="path"/>: it touches that file, or the rules.
    /// </summary>
    public bool Concerns(string path)
    {
        return IsAt(Path) || (NewPath is not null && IsAt(NewPath)) || IsRules(Path) || Then?.Concerns(path) == true;

        bool IsAt(string changed) => string.Equals(changed, path, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith($"{changed}/", StringComparison.OrdinalIgnoreCase);

        static bool IsRules(string changed) => changed.EndsWith(".gitignore", StringComparison.OrdinalIgnoreCase)
            || changed.EndsWith(".gitattributes", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Whether it leaves a folder where git tracks the file <paramref name="path"/>.</summary>
    public bool PutsFolderAt(string path)
    {
        return (Kind == RepositoryChangeKind.ReplaceWithFolder && string.Equals(Path, path, StringComparison.Ordinal))
            || Then?.PutsFolderAt(path) == true;
    }

    /// <summary>Makes the change in <paramref name="clone"/>, and then the second one, if it has one.</summary>
    public async Task MakeAsync(RealClone clone)
    {
        await MakeFirstAsync(clone);
        if (Then is not null)
        {
            await Then.MakeAsync(clone);
        }
    }

    /// <summary>The line for the report, such as <c>Create bin/new.txt</c>.</summary>
    public override string ToString()
    {
        var details = NewPath is null ? string.Empty : $" -> {NewPath}";
        details += Rules is null ? string.Empty : $": {Rules.Replace(Lf, " and ", StringComparison.Ordinal)}";
        return $"{Kind} {Path}{details}{(Then is null ? string.Empty : $", then {Then}")}";
    }

    private async Task MakeFirstAsync(RealClone clone)
    {
        var file = clone.FullPath(Path);
        switch (Kind)
        {
            case RepositoryChangeKind.Edit:
                await File.AppendAllTextAsync(file, $"edited{Lf}");
                break;

            case RepositoryChangeKind.EditWithSameSize:
                await RewriteAsync(file, static content => [.. content.SkipLast(1), .. content.TakeLast(1).Select(static last => (byte)(last ^ 1))]);
                break;

            case RepositoryChangeKind.SaveUnchanged:
                await RewriteAsync(file, static content => content);
                break;

            case RepositoryChangeKind.ChangeLineBreaks:
                await RewriteAsync(file, WithOtherLineBreaks);
                break;

            case RepositoryChangeKind.Delete:
                File.Delete(file);
                break;

            case RepositoryChangeKind.Move:
                File.Move(file, clone.FullPath(NewPath!));
                break;

            case RepositoryChangeKind.GitMove:
                await clone.GitAsync("mv", "--", Path, NewPath!);
                break;

            case RepositoryChangeKind.ReplaceWithFolder:
                File.Delete(file);
                Create(clone, $"{Path}/inner.txt");
                break;

            case RepositoryChangeKind.Untrack:
                await clone.GitAsync("rm", "--quiet", "--cached", "--", Path);
                break;

            case RepositoryChangeKind.EditAndStage:
                await File.AppendAllTextAsync(file, $"edited{Lf}");
                await clone.GitAsync("add", "-f", "--", Path);
                break;

            case RepositoryChangeKind.Create:
                Create(clone, Path);
                break;

            case RepositoryChangeKind.CreateAndStage:
                Create(clone, Path);
                await clone.GitAsync("add", "-f", "--", Path);
                break;

            case RepositoryChangeKind.AddRules:
                await RewriteAsync(file, content => WithRules(content, Rules!));
                break;

            case RepositoryChangeKind.RemoveRule:
                await RewriteAsync(file, content => WithoutRule(content, Rules!));
                break;

            case RepositoryChangeKind.CreateIgnoreFile:
                Create(clone, Path, Rules!);
                break;

            case RepositoryChangeKind.CreateIgnoreFileAndStage:
                Create(clone, Path, Rules!);
                await clone.GitAsync("add", "-f", "--", Path);
                break;

            default:
                throw new InvalidOperationException($"{Kind} is not implemented.");
        }
    }

    /// <summary>Creates a file, and its folder too, which may be there only after another change.</summary>
    private static void Create(RealClone clone, string path, string line = "new")
    {
        var file = clone.FullPath(path);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
        File.WriteAllText(file, $"{line}{Lf}");
    }

    private static async Task RewriteAsync(string file, Func<byte[], byte[]> change)
    {
        await File.WriteAllBytesAsync(file, change(await File.ReadAllBytesAsync(file)));
    }

    /// <summary>The .gitignore with more rules at its end. They start on a line of their own, as an editor writes
    /// them.</summary>
    private static byte[] WithRules(byte[] content, string rules)
    {
        var lineBreak = content.Length == 0 || content[^1] == LineFeed ? string.Empty : Lf;
        return [.. content, .. Encoding.UTF8.GetBytes($"{lineBreak}{rules}{Lf}")];
    }

    /// <summary>
    /// The .gitignore without the first line that holds the rule. Latin-1 has a character for every byte, so all other
    /// lines keep theirs, whatever the encoding of the file is.
    /// </summary>
    private static byte[] WithoutRule(byte[] content, string rule)
    {
        var wanted = Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(rule));
        List<string> lines = [.. Encoding.Latin1.GetString(content).Split(Lf)];
        var index = lines.FindIndex(line => string.Equals(line.Trim(), wanted, StringComparison.Ordinal));
        if (index >= 0)
        {
            lines.RemoveAt(index);
        }

        return Encoding.Latin1.GetBytes(string.Join(Lf, lines));
    }

    /// <summary>The same text with LF for CRLF, or CRLF for LF when it has no CRLF. A binary file stays as it is.</summary>
    private static byte[] WithOtherLineBreaks(byte[] content)
    {
        if (content.Contains(Null))
        {
            return content;
        }

        var hasCrLf = content.AsSpan().IndexOf([CarriageReturn, LineFeed]) >= 0;
        List<byte> changed = [];
        for (var i = 0; i < content.Length; i++)
        {
            var isBeforeLineFeed = i + 1 < content.Length && content[i + 1] == LineFeed;
            if (hasCrLf && content[i] == CarriageReturn && isBeforeLineFeed)
            {
                continue;
            }

            if (!hasCrLf && content[i] == LineFeed)
            {
                changed.Add(CarriageReturn);
            }

            changed.Add(content[i]);
        }

        return [.. changed];
    }
}
