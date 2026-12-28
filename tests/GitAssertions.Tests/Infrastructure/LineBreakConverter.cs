namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// Rewrites every line break of a file as CRLF, or as LF, for the <c>unix2dos</c> and <c>dos2unix</c> of a script
/// (<see cref="GitScript"/>). It works on the bytes, so everything else in the file stays as it is.
/// </summary>
internal static class LineBreakConverter
{
    private static readonly byte CrByte = (byte)LineBreak.Cr[0];

    private static readonly byte LfByte = (byte)LineBreak.Lf[0];

    /// <summary>A line break is an LF or a CRLF; a CR on its own is not one, as it is not for git.</summary>
    public static byte[] Convert(byte[] content, bool toCrlf)
    {
        var converted = new List<byte>(content.Length);

        for (var index = 0; index < content.Length; index++)
        {
            var current = content[index];
            var isCrlf = current == CrByte && index + 1 < content.Length && content[index + 1] == LfByte;
            if (isCrlf)
            {
                index++;
            }

            if (isCrlf || current == LfByte)
            {
                if (toCrlf)
                {
                    converted.Add(CrByte);
                }

                converted.Add(LfByte);
            }
            else
            {
                converted.Add(current);
            }
        }

        return [.. converted];
    }
}
