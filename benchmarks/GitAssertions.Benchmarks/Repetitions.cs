namespace GitAssertions.Benchmarks;

/// <summary>
/// How often BenchmarkDotNet repeats a benchmark. The numbers are low on purpose. Most of a time here is the drive, and
/// that differs from one run to the next by more than further repetitions in one run could correct.
/// </summary>
/// <remarks>
/// So read only a large difference as a gain or a loss, and compare the medians. For a small one, run the old and the
/// new code in turn once more, instead of raising these numbers.
/// <para>
/// The warmed-up jobs use BenchmarkDotNet's strategy for slow and unsteady work, <c>Monitoring</c>, where a repetition
/// is one call. Its usual strategy is for code that takes nanoseconds: it makes some 60 calls before the warm-up, and
/// then repeats a call until half a second is full.
/// </para>
/// </remarks>
internal static class Repetitions
{
    /// <summary>
    /// The call before the measured ones, which loads the code and fills the drive's cache. What it costs is measured on
    /// its own, as the first call.
    /// </summary>
    public const int WarmUp = 1;

    /// <summary>The measured calls of a benchmark that is warmed up.</summary>
    public const int Measured = 3;

    /// <summary>The processes that each measure one first call.</summary>
    public const int FirstCallProcesses = 3;
}
