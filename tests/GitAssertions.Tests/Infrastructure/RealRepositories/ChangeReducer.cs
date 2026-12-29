namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// Looks for the few changes of a long list that already make a check and git disagree, so that a person does not have
/// to read all 50. It makes parts of the list again, each in a clone that was reset, and keeps a part that still shows
/// the difference.
/// </summary>
internal static class ChangeReducer
{
    /// <summary>
    /// A part of <paramref name="changes"/> that shows <paramref name="difference"/>. It is the whole list when the
    /// difference does not come back with the changes that <see cref="RepositoryChange.Concerns"/> finds.
    /// </summary>
    public static async Task<IReadOnlyList<RepositoryChange>> ReduceAsync(
        RealClone clone,
        IReadOnlyList<RepositoryChange> changes,
        AnswerDifference difference)
    {
        RepositoryChange[] part = [.. changes.Where(change => change.Concerns(difference.Path))];
        if (!await ShowsAsync(part))
        {
            return changes;
        }

        while (part.Length > 1)
        {
            var half = part.Length / 2;
            if (await ShowsAsync(part[..half]))
            {
                part = part[..half];
            }
            else if (await ShowsAsync(part[half..]))
            {
                part = part[half..];
            }
            else
            {
                break;
            }
        }

        return part;

        async Task<bool> ShowsAsync(RepositoryChange[] some)
        {
            await clone.ResetAsync();
            foreach (var change in some)
            {
                await change.MakeAsync(clone);
            }

            var (_, differences) = await RealCloneComparison.RunAsync(clone);
            return differences.Contains(difference);
        }
    }
}
