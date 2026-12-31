namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// Finds the tracked files of a clone that have the name of an ignore rule, or are in a folder that has it, whether or
/// not the rule ignores them: <c>TestResult.cs</c> for the rule <c>[Tt]est[Rr]esult*/</c>, which is only about folders.
/// A change to such a file can change what the rule ignores. In a large repository a file chosen at random is hardly
/// ever one of them.
/// </summary>
internal static class FilesNamedByIgnoreRules
{
    /// <summary>
    /// Asks git, with every rule written so that it ignores: without its <c>!</c>, and without the slash at its end.
    /// </summary>
    /// <param name="clone">A clone without changes.</param>
    /// <param name="rules">Its ignore rules, each with the folder of its .gitignore.</param>
    public static async Task<string[]> FindAsync(RealClone clone, IEnumerable<(string Folder, string Rule)> rules)
    {
        // In .git, so that git does not see one more file in the clone.
        const string RulesFile = ".git/gitassertions-rules";
        var file = clone.FullPath(RulesFile);
        await File.WriteAllLinesAsync(file, rules.Select(FromRoot).OfType<string>().Distinct(StringComparer.Ordinal));
        try
        {
            return await clone.PathsAsync("ls-files", "-z", "-i", "-c", $"--exclude-from={RulesFile}");
        }
        finally
        {
            File.Delete(file);
        }
    }

    /// <summary>
    /// The rule as the .gitignore in the root would say it, or null for one such as <c>*</c>, which names nothing.
    /// </summary>
    private static string? FromRoot((string Folder, string Rule) rule)
    {
        var name = rule.Rule.TrimStart('!').TrimEnd('/');
        if (name.Trim('*', '/').Length == 0)
        {
            return null;
        }

        if (rule.Folder.Length == 0)
        {
            return name;
        }

        // A rule with a slash before its end is about one place, and any other about every folder below its file.
        var folder = string.Join('/', rule.Folder.Split('/').Select(IgnoreRuleForPath.Escape));
        return name.Contains('/', StringComparison.Ordinal)
            ? $"/{folder}/{name.TrimStart('/')}"
            : $"/{folder}/**/{name}";
    }
}
