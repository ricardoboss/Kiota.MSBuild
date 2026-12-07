using Xunit;
using Xunit.Abstractions;

namespace Kiota.MSBuild.Tests;

/// <summary>
/// Covers how the local tool manifest is resolved.
/// </summary>
/// <remarks>
/// The manifest has to be searched for at <em>and above</em> the project, the way
/// <c>dotnet tool restore</c> resolves one. Checking only the project folder means a repository
/// that already keeps its manifest at the root gets a second one written inside the project,
/// which then shadows the root manifest and pins a different kiota version - out of reach of
/// whatever keeps the root manifest updated.
/// </remarks>
[Collection(LocalPackageCollection.Name)]
public class ToolManifestTests(LocalPackageFixture pkg, ITestOutputHelper output)
{
    /// <summary>Deliberately not the version pinned by the manifest the package bootstraps.</summary>
    private const string AncestorKiotaVersion = "1.29.0";

    [Fact]
    public void Build_UsesAncestorToolManifest_AndDoesNotBootstrapASecondOne()
    {
        var root = Path.Combine(Path.GetTempPath(), "kiota-msbuild-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, ".config"));

        // A repository-style manifest above the project, pinning a version the package does not ship.
        File.WriteAllText(Path.Combine(root, ".config", "dotnet-tools.json"), $$"""
            {
              "version": 1,
              "isRoot": true,
              "tools": {
                "microsoft.openapi.kiota": {
                  "version": "{{AncestorKiotaVersion}}",
                  "commands": [ "kiota" ],
                  "rollForward": false
                }
              }
            }
            """);

        var consumer = ConsumerProject.Create(pkg, Specs.PetsOnly, root: root);

        try
        {
            var (exit, log) = ProcessRunner.Run(consumer.Directory, "dotnet", "build -c Debug", pkg.PackagesPath);
            output.WriteLine(log);

            Assert.True(exit == 0, $"consumer build failed (exit {exit})");

            Assert.False(File.Exists(consumer.ToolManifest),
                "a second tool manifest was bootstrapped into the project even though one exists above it");

            // Proves which manifest was actually used, rather than merely that none was created.
            Assert.Contains($"\"kiotaVersion\": \"{AncestorKiotaVersion}\"", File.ReadAllText(consumer.LockFile));

            Assert.DoesNotContain("KIOTA004", log);
        }
        finally
        {
            consumer.Delete();
            TryDelete(root);
        }
    }

    [Fact]
    public void Build_WarnsKiota004_WhenAncestorManifestHasNoKiota()
    {
        var root = Path.Combine(Path.GetTempPath(), "kiota-msbuild-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, ".config"));

        // A manifest that exists but does not provide kiota - the package must not silently
        // overwrite it, and the resulting failure should say what is missing.
        File.WriteAllText(Path.Combine(root, ".config", "dotnet-tools.json"), """
            {
              "version": 1,
              "isRoot": true,
              "tools": {}
            }
            """);

        var consumer = ConsumerProject.Create(pkg, Specs.PetsOnly, root: root);

        try
        {
            var (_, log) = ProcessRunner.Run(consumer.Directory, "dotnet", "build -c Debug", pkg.PackagesPath);
            output.WriteLine(log);

            Assert.Contains("KIOTA004", log);
            Assert.False(File.Exists(consumer.ToolManifest),
                "an existing manifest belongs to the consumer and must not be shadowed by a bootstrapped one");
        }
        finally
        {
            consumer.Delete();
            TryDelete(root);
        }
    }

    [Fact]
    public void Build_SkipsToolRestore_WhenManifestIsUnchanged_AndRerunsWhenManifestChanges()
    {
        var consumer = ConsumerProject.Create(pkg, Specs.PetsOnly, pinToolManifest: true);

        try
        {
            var (exit1, log1) = ProcessRunner.Run(consumer.Directory, "dotnet", "build -c Debug -v:normal", pkg.PackagesPath);
            output.WriteLine(log1);
            Assert.True(exit1 == 0, $"initial build failed (exit {exit1})");
            Assert.Contains("dotnet tool restore", log1);

            // Second build with an unchanged manifest skips RestoreKiotaTool via its stamp.
            var (exit2, log2) = ProcessRunner.Run(consumer.Directory, "dotnet", "build -c Debug -v:normal", pkg.PackagesPath);
            output.WriteLine(log2);
            Assert.True(exit2 == 0, $"incremental build failed (exit {exit2})");
            Assert.DoesNotContain("dotnet tool restore", log2);

            // Touching the manifest invalidates the stamp and re-runs `dotnet tool restore`.
            File.SetLastWriteTimeUtc(consumer.ToolManifest, DateTime.UtcNow.AddSeconds(2));
            var (exit3, log3) = ProcessRunner.Run(consumer.Directory, "dotnet", "build -c Debug -v:normal", pkg.PackagesPath);
            output.WriteLine(log3);
            Assert.True(exit3 == 0, $"post-manifest-change build failed (exit {exit3})");
            Assert.Contains("dotnet tool restore", log3);
        }
        finally
        {
            consumer.Delete();
        }
    }

    [Fact]
    public void Build_SkipsToolRestore_WhenRestoreKiotaToolOnBuildIsFalse()
    {
        var root = Path.Combine(Path.GetTempPath(), "kiota-msbuild-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, ".config"));

        File.WriteAllText(Path.Combine(root, ".config", "dotnet-tools.json"), """
            {
              "version": 1,
              "isRoot": true,
              "tools": {
                "microsoft.openapi.kiota": {
                  "version": "1.30.0",
                  "commands": [ "kiota" ],
                  "rollForward": false
                }
              }
            }
            """);

        var consumer = ConsumerProject.Create(pkg, Specs.PetsOnly, root: root);

        try
        {
            var (restoreExit, restoreLog) = ProcessRunner.Run(root, "dotnet", "tool restore", pkg.PackagesPath);
            output.WriteLine(restoreLog);
            Assert.True(restoreExit == 0, $"upfront tool restore failed (exit {restoreExit})");

            var (exit, log) = ProcessRunner.Run(consumer.Directory, "dotnet",
                "build -c Debug -v:normal -p:RestoreKiotaToolOnBuild=false", pkg.PackagesPath);
            output.WriteLine(log);

            Assert.True(exit == 0, $"consumer build failed (exit {exit})");
            Assert.DoesNotContain("dotnet tool restore", log);
            Assert.True(File.Exists(consumer.LockFile), "expected client generation to succeed when tools were already restored");
        }
        finally
        {
            consumer.Delete();
            TryDelete(root);
        }
    }

    private static void TryDelete(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
        catch
        {
            // best-effort cleanup of the temp working directory
        }
    }
}
