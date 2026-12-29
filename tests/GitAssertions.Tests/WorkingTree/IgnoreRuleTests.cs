using GitAssertions.WorkingTree;

namespace GitAssertions.Tests.WorkingTree;

/// <summary>
/// Pins which lines of a <c>.gitignore</c> file <see cref="IgnoreRule"/> takes for a rule with a typing error at its end,
/// which Git and libgit2, the library that reads the rules for the checks, read differently. On Windows no file can have
/// a name that ends in a backslash or a space, so the tests of the checks cannot show there that the valid rules for such
/// names stay as they are.
/// </summary>
public sealed class IgnoreRuleTests
{
    // Trigger: Someone writes a rule for a name that ends in a backslash or a space, or that holds a tab, or leaves
    //          spaces after a rule. A backslash makes the character after it plain.
    // Behavior: Git and libgit2 read each of these rules in the same way, so none of them is changed.
    // Assertion: The rule is not misread, and its pattern is the line as it stands.
    [Theory]
    [InlineData(@"secrets\\")]
    [InlineData(@"secrets\\/")]
    [InlineData(@"secrets\ ")]
    [InlineData("secrets\\\t")]
    [InlineData("my\tsecrets/")]
    [InlineData("secrets/  ")]
    public void Parse_ValidRule_KeepsItAsItIs(string line)
    {
        // Act
        var rule = IgnoreRule.Parse(line);

        // Assert
        rule.ShouldBe(new IgnoreRule(line, IsNegated: false, IsMisread: false));
    }

    // Trigger: A rule ends in a backslash with nothing after it, also behind a plain backslash, before a slash with
    //          spaces after it, alone on its line, or after nothing but spaces.
    // Behavior: Git matches nothing with it, and libgit2 leaves the last backslash out.
    // Assertion: The rule is misread, and its pattern is what libgit2 reads; empty where that matches nothing either.
    [Theory]
    [InlineData(@"secrets\", "secrets")]
    [InlineData(@"secrets\\\", @"secrets\\")]
    [InlineData(@"secrets\/  ", "secrets/  ")]
    [InlineData(@"\", "")]
    [InlineData(@"\/", "")]
    [InlineData(@"  \", "")]
    public void Parse_BackslashAtTheEnd_IsMisread(string line, string readByLibGit2)
    {
        // Act
        var rule = IgnoreRule.Parse(line);

        // Assert
        rule.ShouldBe(new IgnoreRule(readByLibGit2, IsNegated: false, IsMisread: true));
    }
}
