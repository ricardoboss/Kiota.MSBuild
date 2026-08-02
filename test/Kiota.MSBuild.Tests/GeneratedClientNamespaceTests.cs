using Xunit;
using Xunit.Abstractions;

namespace Kiota.MSBuild.Tests;

/// <summary>
/// Covers the documented default for <c>GeneratedClientNamespace</c>.
/// </summary>
/// <remarks>
/// The default has to be applied in the .targets rather than the .props: NuGet imports a package's
/// build/*.props from Microsoft.Common.props, which runs before the .NET SDK assigns RootNamespace.
/// Defaulting it in the .props expands to ".Generated" and kiota rejects it, so a consumer that
/// relies on the documented default cannot build at all. The other tests all set the namespace
/// explicitly, which is why this needs its own case.
/// </remarks>
[Collection(LocalPackageCollection.Name)]
public class GeneratedClientNamespaceTests(LocalPackageFixture pkg, ITestOutputHelper output)
{
    [Fact]
    public void Build_DerivesNamespaceFromRootNamespace_WhenNotSpecified()
    {
        var consumer = ConsumerProject.Create(pkg, Specs.PetsOnly, specifyNamespace: false);

        // Compiles only if the client really landed in Consumer.Generated - the project sets
        // <RootNamespace>Consumer</RootNamespace> and specifies no GeneratedClientNamespace.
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

            Assert.True(exit == 0,
                $"consumer build failed (exit {exit}) - the GeneratedClientNamespace default did not resolve");
            Assert.DoesNotContain("KIOTA003", log);

            var client = Path.Combine(consumer.GeneratedDir, "PetstoreClient.cs");
            Assert.True(File.Exists(client), "generated client class file is missing");
            Assert.Contains("namespace Consumer.Generated", File.ReadAllText(client));
        }
        finally
        {
            consumer.Delete();
        }
    }
}
