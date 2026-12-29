namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// One change that <see cref="RealRepositoriesManualTests"/> makes in a clone. It is data: it is chosen first
/// (<see cref="RandomRepositoryChanges"/>) and made later, so a part of a list of changes can be made again to find the
/// one that matters.
/// </summary>
/// <param name="Kind">What is done.</param>
/// <param name="Path">The file it is done to, or the file that is created.</param>
/// <param name="NewPath">Where the file goes, for the two moves.</param>
internal sealed record RepositoryChange(RepositoryChangeKind Kind, string Path, string? NewPath = null)
{
    private const byte Null = 0;

    private const byte LineFeed = 10;

    private const byte CarriageReturn = 13;

    /// <summary>
    /// Whether it can decide what the checks say about <paramref name="path"/>: it touches that file, or the rules.
    /// </summary>
    public bool Concerns(string path)
    {
        return IsAt(Path) || (NewPath is not null && IsAt(NewPath)) || IsRules(Path);

        bool IsAt(string changed) => string.Equals(changed, path, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith($"{changed}/", StringComparison.OrdinalIgnoreCase);

        static bool IsRules(string changed) => changed.EndsWith(".gitignore", StringComparison.OrdinalIgnoreCase)
            || changed.EndsWith(".gitattributes", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Makes the change in <paramref name="clone"/>.</summary>
    public async Task MakeAsync(RealClone clone)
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

            default:
                throw new InvalidOperationException($"{Kind} is not implemented.");
        }
    }

    /// <summary>The line for the report, such as <c>Create bin/new.txt</c>.</summary>
    public override string ToString()
    {
        return NewPath is null ? $"{Kind} {Path}" : $"{Kind} {Path} -> {NewPath}";
    }

    private static void Create(RealClone clone, string path)
    {
        var file = clone.FullPath(path);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
        File.WriteAllText(file, $"new{Lf}");
    }

    private static async Task RewriteAsync(string file, Func<byte[], byte[]> change)
    {
        await File.WriteAllBytesAsync(file, change(await File.ReadAllBytesAsync(file)));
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
