namespace GitAssertions;

/// <summary>
/// The line breaks for text that must be the same on every operating system, where <see cref="Environment.NewLine"/>
/// cannot be used: it is <c>\r\n</c> on Windows and <c>\n</c> elsewhere.
/// <list type="bullet">
/// <item>A check's message: its lines are joined by <see cref="Lf"/> on every system. So a message, and the snapshot
/// that pins it, reads the same character for character everywhere.</item>
/// <item>The git CLI's output, which the tests read: git ends every line it prints with <see cref="Lf"/>, also on
/// Windows. Split on <see cref="Environment.NewLine"/> there, the whole output stays one line, so a test that reads
/// lines finds none, or checks only the first.</item>
/// <item>A file that a test writes with one particular line break, such as a Windows-style file on Linux.</item>
/// </list>
/// Other text keeps <see cref="Environment.NewLine"/>: what a test prints for a person, and a file in which any line
/// break will do.
/// </summary>
internal static class LineBreak
{
    public const string Lf = "\n";

    /// <summary>
    /// A carriage return on its own, for text that holds one on every system, such as a file a test writes to see
    /// that a tool leaves it alone.
    /// </summary>
    public const string Cr = "\r";

    /// <summary>
    /// A CRLF line break, for text that holds it on every system, such as a Windows-style file a test writes on Linux,
    /// where <see cref="Environment.NewLine"/> is <see cref="Lf"/>.
    /// </summary>
    public const string CrLf = Cr + Lf;
}
