using Xunit;

namespace Kiota.MSBuild.Tests;

/// <summary>
/// Packs the Kiota.MSBuild package once into a throwaway local feed, shared across the
/// integration tests. A unique package version per test run guarantees a cached build
/// in the NuGet global cache can never shadow the freshly packed content.
/// </summary>
public sealed class LocalPackageFixture : IDisposable
{
    public string RepoRoot { get; }
    public string FeedPath { get; }
    public string PackagesPath { get; }
    public string Version { get; }

    private readonly string _root;

    public LocalPackageFixture()
    {
        RepoRoot = FindRepoRoot();
        Version = $"0.0.1-test{DateTime.UtcNow:yyyyMMddHHmmssfff}";
        _root = Path.Combine(Path.GetTempPath(), "kiota-msbuild-tests", Guid.NewGuid().ToString("N"));
        FeedPath = Path.Combine(_root, "feed");
        PackagesPath = Path.Combine(_root, "packages");
        Directory.CreateDirectory(FeedPath);

        var packageProject = Path.Combine(RepoRoot, "Kiota.MSBuild", "Kiota.MSBuild.csproj");

        // Pack the real project with the machine-default packages folder and obj directory.
        // The unique Version above is what prevents NuGet cache shadowing, so no isolation is
        // needed here - and isolating the source pack's restore/obj is actively harmful: it
        // leaves the project's obj pointing at a throwaway folder, which breaks later builds of
        // the project in the same job (a `--no-restore` pack, or a build-then-test sequence).
        var (exit, output) = ProcessRunner.Run(RepoRoot, "dotnet",
            $"pack \"{packageProject}\" -c Release -o \"{FeedPath}\" -p:PackageVersion={Version}");

        if (exit != 0)
            throw new InvalidOperationException($"Packing Kiota.MSBuild failed (exit {exit}):\n{output}");
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, recursive: true);
        }
        catch
        {
            // best-effort cleanup of the temp working directory
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Kiota.MSBuild.slnx")))
            dir = dir.Parent;

        Assert.NotNull(dir);
        return dir.FullName;
    }
}

[CollectionDefinition(Name)]
public sealed class LocalPackageCollection : ICollectionFixture<LocalPackageFixture>
{
    public const string Name = "local-package";
}
