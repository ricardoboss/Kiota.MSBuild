using Xunit;
using Xunit.Abstractions;

namespace Kiota.MSBuild.Tests;

/// <summary>
/// Packs the package, consumes it from a throwaway project, builds, and asserts a Kiota
/// client was generated and compiled into the consumer.
/// </summary>
[Collection(LocalPackageCollection.Name)]
public class GenerateClientTests(LocalPackageFixture pkg, ITestOutputHelper output)
{
    [Fact]
    public void Build_GeneratesAndCompilesClient()
    {
        // Pins the manifest to the project so the bootstrap assertion below cannot be swayed by a
        // manifest that happens to exist above the temp directory on the machine running the tests.
        var consumer = ConsumerProject.Create(pkg, Specs.PetsOnly, pinToolManifest: true);

        // References the generated type, so the build only succeeds if generation ran
        // and the generated sources were added to the compilation.
        consumer.AddSource("Usage.cs", """
            using Consumer.Generated;

            namespace Consumer;

            public static class Usage
            {
                public static System.Type ClientType => typeof(PetstoreClient);
            }
            """);

        try
        {
            var (exit, log) = ProcessRunner.Run(consumer.Directory, "dotnet", "build -c Debug", pkg.PackagesPath);
            output.WriteLine(log);

            Assert.True(exit == 0, $"consumer build failed (exit {exit})");
            Assert.True(File.Exists(Path.Combine(consumer.GeneratedDir, "PetstoreClient.cs")),
                "generated client class file is missing");
            Assert.True(File.Exists(consumer.LockFile), "kiota lock file is missing");
            Assert.True(File.Exists(consumer.ToolManifest),
                "tool manifest was not bootstrapped into the consumer");
        }
        finally
        {
            consumer.Delete();
        }
    }
}
