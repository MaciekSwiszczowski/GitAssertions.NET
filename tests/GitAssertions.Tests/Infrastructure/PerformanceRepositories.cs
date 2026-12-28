using Meziantou.Framework;

using Xunit.v3;

namespace GitAssertions.Tests.Infrastructure;

/// <summary>
/// The class fixture of <see cref="PerformanceManualTests"/>: the large repositories it measures, each built once, before
/// the timeout of the first test that needs it starts, and deleted after the last test.
/// </summary>
/// <remarks>
/// It builds nothing in a constructor or an <c>InitializeAsync</c>: xUnit creates a class fixture even when every test
/// of the class is explicit and none runs, so every plain <c>dotnet test</c> would generate some 200,000 files. And it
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

    // The three builds are kept when they fail too, so the tests on a machine that cannot build the repositories
    // report one cause.
    private Task? _healthyBuild;

    private Task? _build;

    private Task? _largeCopyBuild;

    /// <summary>100,000 tracked files, 100 in each of 1,000 folders, and nothing to report.</summary>
    public string Healthy => FolderOf("healthy");

    /// <summary>
    /// A copy of a healthy repository of 10,000 tracked files. The files are the same, but their timestamps are not
    /// those in the index, so the index is stale: libgit2 has to read a file to know that it did not change. It is not
    /// a copy of <see cref="Healthy"/>, because reading those 100,000 files took one check 98 s.
    /// <see cref="LargeCopy"/> is that copy.
    /// </summary>
    public string Copied => FolderOf("copied");

    /// <summary>
    /// A copy of <see cref="Healthy"/>, with a stale index and all 100,000 files. It is built only for the test tagged
    /// <see cref="TestCategories.PerformanceExtreme"/>, which needs none of the smaller repositories.
    /// </summary>
    public string LargeCopy => FolderOf("large-copy");

    /// <summary>200 tracked files beside 50,000 in an ignored <c>node_modules</c>.</summary>
    public string WithIgnoredFolder => FolderOf("ignored-folder");

    /// <summary>
    /// 10,000 tracked files with an ignored <c>.log</c> file beside each, and a <c>!</c> rule in the nested
    /// <c>.gitignore</c> files.
    /// </summary>
    public string WithIgnoredFiles => FolderOf("ignored-files");

    /// <summary>10,000 tracked files, each of them modified, and 10,000 untracked ones.</summary>
    public string WithChanges => FolderOf("changes");

    /// <summary>
    /// Builds the repositories the test needs when the first such test starts; a later test finds them built.
    /// </summary>
    public async ValueTask OnTestStartingAsync(IXunitTest test)
    {
        var cancellation = TestContext.Current.CancellationToken;
        _directory ??= TemporaryDirectory.Create();
        _healthyBuild ??= GeneratedRepository.CreateAsync(Healthy, FoldersPerLevel, filesPerFolder: 100, cancellation);
        await _healthyBuild;

        if (NeedsLargeCopy(test))
        {
            _largeCopyBuild ??= Task.Run(() => CopyFolder(Healthy, LargeCopy), cancellation);
            await _largeCopyBuild;
        }
        else
        {
            _build ??= BuildSmallerAsync(cancellation);
            await _build;
        }
    }

    public ValueTask OnTestFinishedAsync(IXunitTest test)
    {
        return ValueTask.CompletedTask;
    }

    public void Dispose()
    {
        _directory?.Dispose();
    }

    private static bool NeedsLargeCopy(IXunitTest test)
    {
        return test.Traits.TryGetValue("Category", out var categories)
            && categories.Contains(TestCategories.PerformanceExtreme);
    }

    /// <summary>Builds every repository but <see cref="Healthy"/> and <see cref="LargeCopy"/>.</summary>
    private async Task BuildSmallerAsync(CancellationToken cancellation)
    {
        await GeneratedRepository.CreateAsync(WithIgnoredFolder, foldersPerLevel: 2, filesPerFolder: 25, cancellation);
        AddIgnoredFolder(WithIgnoredFolder);

        await GeneratedRepository.CreateAsync(
            WithIgnoredFiles, FoldersPerLevel, filesPerFolder: 10, cancellation, $"*.log{Lf}!keep.log{Lf}");
        AddFileBesideEach(WithIgnoredFiles, ".log");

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
        Parallel.ForEach(TrackedFiles(root), static file => File.AppendAllText(file, GeneratedRepository.Line));
        AddFileBesideEach(root, ".new");
    }

    /// <summary>Puts a new file beside every tracked one, with the same name but for its extension.</summary>
    private static void AddFileBesideEach(string root, string extension)
    {
        Parallel.ForEach(
            TrackedFiles(root),
            file => File.WriteAllText(Path.ChangeExtension(file, extension), GeneratedRepository.Line));
    }

    /// <summary>The tracked files, listed before a caller writes the first new one beside them.</summary>
    private static string[] TrackedFiles(string root)
    {
        return Directory.GetFiles(root, GeneratedRepository.FilePattern, SearchOption.AllDirectories);
    }
}
