using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GitAssertions.Logging;

/// <summary>
/// One entry of the run log (<see cref="RunLog"/>), printed as an indented JSON object with a field for each property,
/// in the order they stand here. A run writes two: <see cref="Started"/> before it, and <see cref="Finished"/> or
/// <see cref="Failed"/> after it. A property that is null is left out.
/// </summary>
internal sealed record RunLogEntry
{
    private const int RunIdLength = 8;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,

        // The default encoder also escapes what matters only inside HTML, such as < and ', and every letter outside
        // ASCII. A person reads this file, and no browser does.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly string LibraryVersion = typeof(GitAssert).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";

    // ReSharper disable UnusedAutoPropertyAccessor.Global - the JSON serializer reads the properties
    public required DateTimeOffset Time { get; init; }

    public required string Event { get; init; }

    /// <summary>Shared by the entries of one run, because runs that go on at the same time mix theirs.</summary>
    public required string RunId { get; init; }

    public required string Repo { get; init; }

    /// <summary>What is checked out, as <see cref="CheckedOutBranch"/> puts it.</summary>
    public string? Branch { get; init; }

    public bool? Healthy { get; init; }

    /// <summary>The time of opening the repository and running the checks.</summary>
    public double? DurationMs { get; init; }

    /// <summary>The managed memory the run allocated, freed or not. The native memory of libgit2 is not in it.</summary>
    public long? AllocatedKB { get; init; }

    public int? TrackedFiles { get; init; }

    /// <summary>The version of GitAssertions, with the commit it was built from.</summary>
    public string Version { get; } = LibraryVersion;

    /// <summary>The offending files of each failing check, under the name of the check.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>>? Files { get; init; }

    /// <summary>The message of the result, one item for each line. In one string every line break would be a \n.</summary>
    public IReadOnlyList<string>? Report { get; init; }

    /// <summary>The exception with its stack trace, one item for each line.</summary>
    public IReadOnlyList<string>? Exception { get; init; }
    // ReSharper restore UnusedAutoPropertyAccessor.Global

    public static RunLogEntry Started(string repo)
    {
        return new RunLogEntry
        {
            Time = DateTimeOffset.Now,
            Event = "started",
            RunId = Guid.NewGuid().ToString("N")[..RunIdLength],
            Repo = repo,
        };
    }

    public RunLogEntry Finished(RunAllResult result)
    {
        return this with
        {
            Event = "finished",
            Healthy = result.IsHealthy,
            TrackedFiles = result.TrackedFileCount,
            Files = result.Failures.ToDictionary(
                static failure => failure.Rule,
                static failure => failure.Files,
                StringComparer.Ordinal),
            Report = Lines(result.Message),
        };
    }

    public RunLogEntry Failed(Exception exception)
    {
        return this with { Event = "failed", Exception = Lines(exception.ToString()) };
    }

    public string ToJson()
    {
        return JsonSerializer.Serialize(this, Json);
    }

    private static string[] Lines(string text)
    {
        return text.ReplaceLineEndings().Split(Environment.NewLine);
    }
}
