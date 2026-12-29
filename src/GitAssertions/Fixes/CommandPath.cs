using System.Buffers;
using System.Text;

namespace GitAssertions.Fixes;

/// <summary>
/// How a path is written in a fix command: which paths may go in (<see cref="IsShellSafe"/>), and in what form
/// (<see cref="Format"/>).
/// <para>
/// A fix command is text. When a check fails in a test, its message has a <c>Fix:</c> section with a command such as
/// <c>git add -- :/src/a.cs</c>. Neither the library nor the test runs it. The person or the agent who reads the
/// message may paste it into a terminal.
/// </para>
/// <para>
/// The library cannot know which terminal that is: bash, PowerShell or cmd, open in any folder of the repository. So the
/// path must mean the same in all of them. A command that git runs only in the root of the repository has a label that
/// says so. The rules are in docs/specification.md (Common format, Shell-safe paths).
/// </para>
/// </summary>
internal static class CommandPath
{
    /// <summary>The longest path that can be shell-safe.</summary>
    public const int LongestPath = 200;

    /// <summary>
    /// Written in front of a path. Git then reads the path from the root of the repository, in whichever folder the
    /// command is run. Git calls this pathspec magic.
    /// https://git-scm.com/docs/gitglossary#Documentation/gitglossary.txt-pathspec
    /// </summary>
    private const string FromRootPrefix = ":/";

    /// <summary>
    /// The same as <see cref="FromRootPrefix"/>, for a path that begins with one of
    /// <see cref="PathspecMagicCharacters"/>. The second colon ends the magic, so git reads that character as part of
    /// the path.
    /// </summary>
    private const string FromRootPrefixBeforePunctuation = ":/:";

    /// <summary>
    /// The characters of <see cref="SafePunctuation"/> that git reads as more pathspec magic right after
    /// <see cref="FromRootPrefix"/>. It knows no such magic, so <c>git add -- :/_config.yml</c> stops with
    /// "Unimplemented pathspec magic '_'". A character added to <see cref="SafePunctuation"/> may belong here too.
    /// https://github.com/git/git/blob/v2.56.0/ctype.c (GIT_PATHSPEC_MAGIC)
    /// </summary>
    private const string PathspecMagicCharacters = "-_,=@";

    /// <summary>
    /// The characters a path may hold and still go into a command without quotes. A path with any other shell-safe
    /// character, such as a space, a non-ASCII letter, or <c>+ , = @</c>, is wrapped in double quotes, where those are
    /// literal in bash, PowerShell and cmd alike. The prefix in front of the path needs no quotes in any of the three.
    /// </summary>
    private static readonly SearchValues<char> BareCharacters =
        SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789._-/");

    /// <summary>
    /// The characters other than letters and digits that a shell-safe path may hold. Every other character counts as
    /// unsafe, the colon of git's pathspec magic, such as <c>:(top)</c>, among them.
    /// </summary>
    private static readonly SearchValues<char> SafePunctuation = SearchValues.Create(" ._-/+,=@");

    /// <summary>
    /// True when <paramref name="path"/> is safe to paste into bash, PowerShell and cmd: it is no longer than
    /// <see cref="LongestPath"/>, and every character is a Unicode letter or digit or one of
    /// <see cref="SafePunctuation"/>. Control and format characters, quotes, and every shell operator fail it. No
    /// single escaping is right for all three shells, so a path that fails is never quoted or escaped into a command.
    /// </summary>
    public static bool IsShellSafe(GitPath path)
    {
        if (path.Length > LongestPath)
        {
            return false;
        }

        // By rune and not by char, because a letter outside the Basic Multilingual Plane is two chars. Half of such a
        // pair is not text: it comes out as the replacement character, which is no letter, so the path is unsafe.
        foreach (var rune in path.AsSpan().EnumerateRunes())
        {
            if (!Rune.IsLetterOrDigit(rune) && !(rune.IsBmp && SafePunctuation.Contains((char)rune.Value)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// A shell-safe path as a command takes it: read from the root of the repository, and in double quotes when it
    /// holds a character that is not one of <see cref="BareCharacters"/>. So <c>src/a.cs</c> becomes
    /// <c>:/src/a.cs</c>, and <c>docs/my notes.md</c> becomes <c>":/docs/my notes.md"</c>.
    /// </summary>
    public static string Format(GitPath path)
    {
        var prefix = PathspecMagicCharacters.Contains(path.Value[0]) ? FromRootPrefixBeforePunctuation : FromRootPrefix;
        return path.AsSpan().ContainsAnyExcept(BareCharacters) ? $"\"{prefix}{path}\"" : prefix + path;
    }

    /// <summary>
    /// A shell-safe path for a command that has to run in the root of the repository, because it refuses the prefix of
    /// <see cref="Format"/>, as <c>git mv</c> does. It is quoted in the same way: <c>src/a.cs</c> stays as it is, and
    /// <c>docs/my notes.md</c> becomes <c>"docs/my notes.md"</c>.
    /// </summary>
    public static string FormatForRoot(GitPath path)
    {
        return path.AsSpan().ContainsAnyExcept(BareCharacters) ? $"\"{path}\"" : path.Value;
    }
}
