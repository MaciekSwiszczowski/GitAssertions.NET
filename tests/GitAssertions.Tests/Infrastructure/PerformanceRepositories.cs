using Meziantou.Framework;

using Xunit.v3;

namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// The class fixture of <see cref="PerformanceTests"/>: the four large repositories it measures, built once, before the
/// first test's timeout starts, and deleted after the last test.
/// </summary>
/// <remarks>
/// It builds nothing in a constructor or an <c>InitializeAsync</c>: xUnit creates a class fixture even when every test
/// of the class is explicit and none runs, so every plain <c>dotnet test</c> would generate some 180,000 files. And it
/// is not left to the test class's own <c>InitializeAsync</c>, which counts against the test's timeout.
/// <see cref="OnTestStartingAsync"/> is called only for a test that does run, and before its timeout starts (measured
/// on xUnit 4.0.4; https://xunit.net/releases/v3/4.0.0, "fixtures to get notified of test execution pipeline events").
/// </remarks>
public sealed class PerformanceRepositories : INotifyTestLifecycleAsync, IDisposable
{
    private const int FoldersPerLevel = 10;

    private const int IgnoredPackages = 500;

    private const int FilesPerIgnoredPackage = 100;

    private TemporaryDirectory? _directory;

    // Kept when it fails too, so four tests on a machine that cannot build the repositories report one cause.
    private Task? _build;

    /// <summary>100,000 tracked files, 100 in each of 1,000 folders, and nothing to report.</summary>
    public string Healthy => FolderOf("healthy");

    /// <summary>
    /// A copy of a healthy repository of 10,000 tracked files. The files are the same but their timestamps are not those
    /// in the index, so the index is stale: libgit2 has to read a file to know that it did not change. Not a copy of
    /// <see cref="Healthy"/>: reading 100,000 files took one check 98 s (docs/tasks.md, T11.2).
    /// </summary>
    public string Copied => FolderOf("copied");

    /// <summary>200 tracked files beside 50,000 in an ignored <c>node_modules</c>.</summary>
    public string WithIgnoredFolder => FolderOf("ignored-folder");

    /// <summary>10,000 tracked files, each of them modified, and 10,000 untracked ones.</summary>
    public string WithChanges => FolderOf("changes");

    /// <summary>Builds the repositories when the first test starts; a later test finds them built.</summary>
    public async ValueTask OnTestStartingAsync(IXunitTest test)
    {
        _build ??= BuildAsync(TestContext.Current.CancellationToken);
        await _build;
    }

    public ValueTask OnTestFinishedAsync(IXunitTest test)
    {
        return ValueTask.CompletedTask;
    }

    public void Dispose()
    {
        _directory?.Dispose();
    }

    private async Task BuildAsync(CancellationToken cancellation)
    {
        _directory = TemporaryDirectory.Create();

        await GeneratedRepository.CreateAsync(Healthy, FoldersPerLevel, filesPerFolder: 100, cancellation);

        await GeneratedRepository.CreateAsync(WithIgnoredFolder, foldersPerLevel: 2, filesPerFolder: 25, cancellation);
        AddIgnoredFolder(WithIgnoredFolder);

        await GeneratedRepository.CreateAsync(WithChanges, FoldersPerLevel, filesPerFolder: 10, cancellation);
        CopyFolder(WithChanges, Copied);   // before the changes, so it is healthy
        ChangeEveryFile(WithChanges);
    }

    private string FolderOf(string name)
    {
        return _directory!.GetFullPath(name);
    }

    private static void CopyFolder(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (var folder in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, folder)));
        }

        Parallel.ForEach(
            Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories),
            file => File.Copy(file, Path.Combine(target, Path.GetRelativePath(source, file))));
    }

    private static void AddIgnoredFolder(string root)
    {
        Parallel.For(0, IgnoredPackages, package =>
        {
            var folder = Path.Combine(root, "node_modules", $"package-{package}");
            Directory.CreateDirectory(folder);
            for (var file = 0; file < FilesPerIgnoredPackage; file++)
            {
                File.WriteAllText(Path.Combine(folder, $"file-{file}.js"), GeneratedRepository.Line);
            }
        });
    }

    /// <summary>Edits every tracked file and puts a new one, untracked, beside it.</summary>
    private static void ChangeEveryFile(string root)
    {
        // Listed before the first new file is written, so no new file is taken for a tracked one.
        var tracked = Directory.GetFiles(root, GeneratedRepository.FilePattern, SearchOption.AllDirectories);
        Parallel.ForEach(tracked, static file =>
        {
            File.AppendAllText(file, GeneratedRepository.Line);
            File.WriteAllText(Path.ChangeExtension(file, ".new"), GeneratedRepository.Line);
        });
    }
}
