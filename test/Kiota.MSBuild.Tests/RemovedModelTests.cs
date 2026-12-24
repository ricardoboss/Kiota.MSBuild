using Xunit;
using Xunit.Abstractions;

namespace Kiota.MSBuild.Tests;

[Collection(LocalPackageCollection.Name)]
public class RemovedModelTests(LocalPackageFixture pkg, ITestOutputHelper output)
{
    [Theory]
    [InlineData("Build")]
    [InlineData("RegenerateClient;Build")]
    public void Build_Succeeds_WhenModelIsRemoved(string targets)
    {
        var consumer = ConsumerProject.Create(pkg, Specs.PetsAndOwners);

        try
        {
            var first = ProcessRunner.Run(consumer.Directory, "dotnet", "build -c Debug", pkg.PackagesPath);
            Assert.True(first.ExitCode == 0, first.Output);

            var ownerModel = Path.Combine(consumer.GeneratedDir, "Models", "Owner.cs");
            Assert.True(File.Exists(ownerModel), "Owner model should exist after the first build");

            consumer.ReplaceSpec(Specs.PetsOnly);
            var second = ProcessRunner.Run(consumer.Directory, "dotnet", $"build -c Debug -t:{targets}", pkg.PackagesPath);
            output.WriteLine(second.Output);

            Assert.False(File.Exists(ownerModel), "Owner model should be gone after the update");
            Assert.True(second.ExitCode == 0, second.Output);
            Assert.DoesNotContain("CS2002", second.Output);
        }
        finally
        {
            consumer.Delete();
        }
    }
}
