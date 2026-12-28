namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// Splits a line of a script (<see cref="GitScript"/>) into words. A word may stand in double quotes, and then it may
/// hold spaces. A line that does not fit its instruction throws, and the message names the script and the line.
/// </summary>
internal static class ScriptLine
{
    private const char Quote = '"';

    /// <summary>
    /// Splits <paramref name="arguments"/> into words, and checks there are <paramref name="expectedCount"/> of them.
    /// </summary>
    public static string[] ReadWords(string where, string line, string arguments, string form, int expectedCount)
    {
        List<string> words = [];
        var position = 0;

        while (true)
        {
            while (position < arguments.Length && arguments[position] == ' ')
            {
                position++;
            }

            if (position == arguments.Length)
            {
                break;
            }

            if (arguments[position] == Quote)
            {
                var closing = arguments.IndexOf(Quote, position + 1);
                if (closing < 0)
                {
                    throw new InvalidOperationException(
                        $"{where}: a double quote is never closed in \"{line}\"; "
                        + "close it, and leave double quotes out of quoted content.");
                }

                if (closing + 1 < arguments.Length && arguments[closing + 1] != ' ')
                {
                    throw MisplacedQuote(where, line);
                }

                words.Add(arguments[(position + 1)..closing]);
                position = closing + 1;
            }
            else
            {
                var end = arguments.IndexOf(' ', position);
                if (end < 0)
                {
                    end = arguments.Length;
                }

                var word = arguments[position..end];
                if (word.Contains(Quote))
                {
                    throw MisplacedQuote(where, line);
                }

                words.Add(word);
                position = end;
            }
        }

        if (words.Count != expectedCount)
        {
            // Too many words is most often content or a path with spaces and no quotes.
            var hint = words.Count > expectedCount ? " A word with spaces goes in double quotes." : string.Empty;
            throw ExpectedForm(where, form, line, hint);
        }

        // The path is the last word of every form. Quotes make an empty one possible, and it would resolve to the
        // working directory and fail in the file API without naming the line.
        if (words[^1].Length == 0)
        {
            throw ExpectedForm(where, form, line, " The path is empty.");
        }

        return [.. words];
    }

    /// <summary>The error for a line that does not have the <paramref name="form"/> of its instruction.</summary>
    public static InvalidOperationException ExpectedForm(
        string where, string form, string line, string hint = "")
    {
        return new InvalidOperationException($"{where}: expected \"{form}\", got \"{line}\".{hint}");
    }

    private static InvalidOperationException MisplacedQuote(string where, string line)
    {
        return new InvalidOperationException(
            $"{where}: a double quote must open or close a whole word in \"{line}\"; "
            + "leave double quotes out of content.");
    }
}
