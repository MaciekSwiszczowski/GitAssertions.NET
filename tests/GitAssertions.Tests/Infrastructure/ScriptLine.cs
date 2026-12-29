namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// One line of a script (<see cref="GitScript"/>): an instruction, such as <c>echo</c>, and its arguments. It splits
/// the arguments into words. A word may stand in double quotes, and then it may hold spaces. A line that does not fit
/// its instruction gives an error that names the script and the line.
/// </summary>
internal sealed class ScriptLine
{
    private const char Quote = '"';

    /// <param name="scriptFile">The script, for the errors.</param>
    /// <param name="number">The number of the line in the script, from 1, for the errors.</param>
    /// <param name="text">The line, without spaces around it.</param>
    public ScriptLine(string scriptFile, int number, string text)
    {
        Where = $"{Path.GetFileName(scriptFile)} line {number}";
        Text = text;

        var space = text.IndexOf(' ');
        Instruction = space < 0 ? text : text[..space];
        Arguments = space < 0 ? string.Empty : text[(space + 1)..];
    }

    /// <summary>The place of the line, as an error or the test output names it: the script and the number.</summary>
    public string Where { get; }

    /// <summary>The whole line.</summary>
    public string Text { get; }

    /// <summary>The first word.</summary>
    public string Instruction { get; }

    /// <summary>Everything after the first word, as written.</summary>
    public string Arguments { get; }

    /// <summary>Splits the arguments into words, and checks there are <paramref name="expectedCount"/> of them.</summary>
    /// <param name="form">What the line should look like, for the error: <c>unix2dos &lt;path&gt;</c>.</param>
    /// <param name="expectedCount">The number of words in that form, without the instruction.</param>
    public string[] ReadWords(string form, int expectedCount)
    {
        List<string> words = [];
        var position = 0;

        while (true)
        {
            while (position < Arguments.Length && Arguments[position] == ' ')
            {
                position++;
            }

            if (position == Arguments.Length)
            {
                break;
            }

            if (Arguments[position] == Quote)
            {
                var closing = Arguments.IndexOf(Quote, position + 1);
                if (closing < 0)
                {
                    throw new InvalidOperationException(
                        $"{Where}: a double quote is never closed in \"{Text}\"; "
                        + "close it, and leave double quotes out of quoted content.");
                }

                if (closing + 1 < Arguments.Length && Arguments[closing + 1] != ' ')
                {
                    throw MisplacedQuote();
                }

                words.Add(Arguments[(position + 1)..closing]);
                position = closing + 1;
            }
            else
            {
                var end = Arguments.IndexOf(' ', position);
                if (end < 0)
                {
                    end = Arguments.Length;
                }

                var word = Arguments[position..end];
                if (word.Contains(Quote))
                {
                    throw MisplacedQuote();
                }

                words.Add(word);
                position = end;
            }
        }

        if (words.Count != expectedCount)
        {
            // Too many words is most often content or a path with spaces and no quotes.
            var hint = words.Count > expectedCount ? " A word with spaces goes in double quotes." : string.Empty;
            throw ExpectedForm(form, hint);
        }

        // The path is the last word of every form. Quotes make an empty one possible, and it would resolve to the
        // working directory and fail in the file API without naming the line.
        if (words[^1].Length == 0)
        {
            throw ExpectedForm(form, " The path is empty.");
        }

        return [.. words];
    }

    /// <summary>The error for a line that does not have the <paramref name="form"/> of its instruction.</summary>
    public InvalidOperationException ExpectedForm(string form, string hint = "")
    {
        return new InvalidOperationException($"{Where}: expected \"{form}\", got \"{Text}\".{hint}");
    }

    private InvalidOperationException MisplacedQuote()
    {
        return new InvalidOperationException(
            $"{Where}: a double quote must open or close a whole word in \"{Text}\"; "
            + "leave double quotes out of content.");
    }
}
