namespace GitAssertions.Testing;

/// <summary>
/// The author and committer of the commits a <see cref="GitCli"/> call makes, and their date. Git takes all three from
/// the environment the runner sets, never from the machine's config or clock, so a commit is the same on every machine.
/// </summary>
/// <param name="Name">The author's and the committer's name.</param>
/// <param name="Email">The author's and the committer's email address.</param>
/// <param name="When">
/// The author and committer date. Git keeps whole seconds and the offset from UTC, so a fraction of a second is lost.
/// </param>
public sealed record GitSignature(string Name, string Email, DateTimeOffset When);
