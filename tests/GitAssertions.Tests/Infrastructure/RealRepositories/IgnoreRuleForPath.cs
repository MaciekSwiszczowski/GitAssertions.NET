using System.Text;

namespace GitAssertions.Tests.Infrastructure.RealRepositories;

/// <summary>
/// Makes up ignore rules about a path, such as <c>build/</c> or <c>!/src/build</c> for <c>src/build</c>.
/// <see cref="RandomRepositoryChanges"/> adds them to a <c>.gitignore</c>, so that a rule meets a file that was changed
/// as well. It is the opposite of <see cref="IgnoreRuleExample"/>, which makes up a path for a rule.
/// </summary>
internal static class IgnoreRuleForPath
{
    /// <summary>
    /// One rule, or two with a line break between them. No form matches a whole repository, because everything else in it
    /// would then be ignored too, and nothing could be seen there any more.
    /// </summary>
    /// <param name="random">Chooses the form of the rule.</param>
    /// <param name="folder">The folder of the .gitignore, or the empty text for the root.</param>
    /// <param name="path">A path below that folder. It may be a file, a folder, or gone.</param>
    public static string Choose(Random random, string folder, string path)
    {
        string[] names = [.. path[(folder.Length == 0 ? 0 : folder.Length + 1)..].Split('/').Select(Escape)];
        var name = names[^1];
        var whole = string.Join('/', names);
        if (names.Length == 1)
        {
            return random.Next(6) switch
            {
                0 => name,
                1 => $"{name}/",
                2 => $"/{name}",
                3 => $"/{name}/",
                4 => $"!{name}",
                _ => $"!{name}/",
            };
        }

        var parent = string.Join('/', names[..^1]);
        return random.Next(12) switch
        {
            0 => name,
            1 => $"{name}/",
            2 => $"/{whole}",
            3 => $"{whole}/",
            4 => $"!{name}",
            5 => $"!{name}/",
            6 => $"!/{whole}",
            7 => $"/{parent}/",
            8 => $"!/{parent}/",
            9 => $"/{parent}/*{Lf}!/{whole}",
            10 => $"/{parent}/*{Path.GetExtension(name)}",
            _ => $"**/{names[^2]}/{name}",
        };
    }

    /// <summary>
    /// The name as a rule writes it: with a backslash before a character that has a meaning there. A <c>!</c> and a
    /// <c>#</c> have one only at the start of a line, and a space only at its end.
    /// </summary>
    public static string Escape(string name)
    {
        var escaped = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            var needsBackslash = name[i] switch
            {
                '*' or '?' or '[' or '\\' => true,
                '!' or '#' => i == 0,
                ' ' => i == name.Length - 1,
                _ => false,
            };
            escaped.Append(needsBackslash ? "\\" : string.Empty).Append(name[i]);
        }

        return escaped.ToString();
    }
}
