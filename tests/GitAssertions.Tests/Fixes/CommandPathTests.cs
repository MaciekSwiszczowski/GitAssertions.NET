using GitAssertions.Fixes;
using GitAssertions.Tests.FailureMessages;

namespace GitAssertions.Tests.Fixes;

/// <summary>
/// Pins which paths may go into a fix command (<see cref="CommandPath.IsShellSafe"/>), and how they are written there
/// (<see cref="CommandPath.Format"/>). Such a command is text in the message of a failed check, and whoever reads the
/// message may paste it into bash, PowerShell or cmd, in any folder of the repository. So a path that means something
/// else in any of the three must stay out.
/// </summary>
/// <remarks>
/// What a message does with an unsafe path, such as the note that names it, is in
/// <see cref="FailureMessageSafetyTests"/>. <see cref="OfferedCommandsTests"/> runs whole commands with real git.
/// </remarks>
public sealed class CommandPathTests
{
    /// <summary>The most characters a shell-safe path may have.</summary>
    private const int LongestPath = 200;

    // Trigger: A file has an ordinary name: ASCII letters and digits, letters or digits of another script, one of them
    //          outside the Basic Multilingual Plane (U+20000), or any of the allowed punctuation.
    // Behavior: No shell reads anything into these characters inside double quotes, so the path may go into a command.
    // Assertion: IsShellSafe is true in each row.
    [Theory]
    [InlineData("src/Program1.cs")]
    [InlineData("docs/café.md")]
    [InlineData("docs/日本語.md")]
    [InlineData("docs/\U00020000.md")]
    [InlineData("docs/٣.md")]
    [InlineData("my notes.md")]
    [InlineData(".gitignore")]
    [InlineData("_config.yml")]
    [InlineData("-dash.txt")]
    [InlineData("bin/")]
    [InlineData("c++.txt")]
    [InlineData("a,b.txt")]
    [InlineData("key=value.txt")]
    [InlineData("@types/index.d.ts")]
    public void IsShellSafe_OrdinaryName_IsTrue(string path)
    {
        // Assert
        CommandPath.IsShellSafe(new GitPath(path)).ShouldBeTrue();
    }

    // Trigger: A file name holds one character that is not allowed, first, in the middle or last: an ASCII character
    //          that some shell or git gives a meaning to, a control character, an invisible format character, or an
    //          emoji, which is neither a letter nor a digit.
    // Behavior: One such character is enough to keep the path out of every command.
    // Assertion: IsShellSafe is false in each row.
    [Theory]
    [InlineData("a$b.txt")]
    [InlineData("a`b.txt")]
    [InlineData("a\"b.txt")]
    [InlineData("a'b.txt")]
    [InlineData("a%b.txt")]
    [InlineData("a!b.txt")]
    [InlineData("a^b.txt")]
    [InlineData("a&b.txt")]
    [InlineData("a|b.txt")]
    [InlineData("a;b.txt")]
    [InlineData("a<b.txt")]
    [InlineData("a>b.txt")]
    [InlineData("a(b.txt")]
    [InlineData("a)b.txt")]
    [InlineData("a*b.txt")]
    [InlineData("a?b.txt")]
    [InlineData("a[b.txt")]
    [InlineData("a]b.txt")]
    [InlineData("a{b.txt")]
    [InlineData("a}b.txt")]
    [InlineData("a#b.txt")]
    [InlineData("a~b.txt")]
    [InlineData("a:b.txt")]
    [InlineData("a\\b.txt")]
    [InlineData("a\tb.txt")]
    [InlineData($"a{Lf}b.txt")]
    [InlineData($"a{Cr}b.txt")]
    [InlineData("a\u001Bb.txt")]
    [InlineData("a\u202Eb.txt")]
    [InlineData("a\u200Bb.txt")]
    [InlineData("a\U0001F600b.txt")]
    [InlineData("$ab.txt")]
    [InlineData("ab.txt;")]
    public void IsShellSafe_OneCharacterNotAllowed_IsFalse(string path)
    {
        // Assert
        CommandPath.IsShellSafe(new GitPath(path)).ShouldBeFalse();
    }

    // Trigger: A file name on Windows holds half of a surrogate pair, the two UTF-16 characters that together make one
    //          character such as an emoji. NTFS allows it, although it is not valid text.
    // Behavior: No shell can be trusted to pass it on unchanged, so the path stays out of every command.
    // Assertion: IsShellSafe is false for a first half and for a second half.
    [Fact]
    public void IsShellSafe_HalfOfASurrogatePair_IsFalse()
    {
        // Assert
        CommandPath.IsShellSafe(new GitPath("a\uD840b.txt")).ShouldBeFalse();
        CommandPath.IsShellSafe(new GitPath("a\uDC00b.txt")).ShouldBeFalse();
    }

    // Trigger: A path of plain letters is as long as a message prints whole, or one character longer.
    // Behavior: The longer one is shortened where the message lists it, so a reader could not compare it with the
    //           command. It stays out of the command.
    // Assertion: IsShellSafe is true for 200 characters and false for 201.
    [Theory]
    [InlineData(LongestPath, true)]
    [InlineData(LongestPath + 1, false)]
    public void IsShellSafe_PathAtTheLengthLimit_IsTrueUpToTheLimit(int length, bool expected)
    {
        // Arrange
        var path = new string('a', length);

        // Assert
        CommandPath.IsShellSafe(new GitPath(path)).ShouldBe(expected);
    }

    // Trigger: A check reports a shell-safe path that holds a character other than an ASCII letter, a digit, ".", "_",
    //          "-", "/": a space, a "+", ",", "=" or "@", or a letter or digit of another script, a Japanese letter, a
    //          letter outside the Basic Multilingual Plane (U+20000), an Arabic-Indic digit (U+0663).
    // Behavior: The command wraps that path, with the ":/" in front of it, in double quotes, where the character is literal in bash, PowerShell and
    //           cmd alike; a path of only those characters stays bare.
    // Assertion: The path reads exactly as given in each row.
    [Theory]
    [InlineData("src/Plain_name-1.0.cs", ":/src/Plain_name-1.0.cs")]
    [InlineData("docs/my notes.md", "\":/docs/my notes.md\"")]
    [InlineData("docs/café.md", "\":/docs/café.md\"")]
    [InlineData("c++/main.cpp", "\":/c++/main.cpp\"")]
    [InlineData("a,b.txt", "\":/a,b.txt\"")]
    [InlineData("key=value.txt", "\":/key=value.txt\"")]
    [InlineData("user@host.txt", "\":/user@host.txt\"")]
    [InlineData("docs/日本語.md", "\":/docs/日本語.md\"")]
    [InlineData("docs/\U00020000.md", "\":/docs/\U00020000.md\"")]
    [InlineData("docs/٣.md", "\":/docs/٣.md\"")]
    public void Format_AnyShellSafePath_QuotedUnlessPlain(string path, string expected)
    {
        // Assert
        CommandPath.Format(new GitPath(path)).ShouldBe(expected);
    }

    // Trigger: A check reports a path at the root whose first character is punctuation, such as _config.yml or @types/.
    // Behavior: Git reads a "-", "_", ",", "=" or "@" after ":/" as more pathspec magic and refuses the command, so the
    //           path starts with ":/:", which ends the magic. Any other first character follows ":/" directly.
    // Assertion: The path reads exactly as given in each row.
    [Theory]
    [InlineData("-dash.txt", ":/:-dash.txt")]
    [InlineData("_config.yml", ":/:_config.yml")]
    [InlineData(",comma.txt", "\":/:,comma.txt\"")]
    [InlineData("=equals.txt", "\":/:=equals.txt\"")]
    [InlineData("@types/index.d.ts", "\":/:@types/index.d.ts\"")]
    [InlineData("+plus.txt", "\":/+plus.txt\"")]
    [InlineData(" space.txt", "\":/ space.txt\"")]
    [InlineData(".editorconfig", ":/.editorconfig")]
    public void Format_PathBeginsWithPunctuation_NeverReadAsMoreMagic(string path, string expected)
    {
        // Assert
        CommandPath.Format(new GitPath(path)).ShouldBe(expected);
    }
}
