namespace Kiota.MSBuild.Tests;

/// <summary>
/// Scaffolds a throwaway consumer project that references the packed Kiota.MSBuild
/// package from the local feed and generates a client from a local spec file.
/// </summary>
internal sealed class ConsumerProject
{
    public string Directory { get; }
    public string GeneratedDir => Path.Combine(Directory, "Generated");
    public string SpecPath => Path.Combine(Directory, "petstore.yaml");
    public string LockFile => Path.Combine(GeneratedDir, "kiota-lock.json");
    public string ToolManifest => Path.Combine(Directory, ".config", "dotnet-tools.json");

    private ConsumerProject(string directory) => Directory = directory;

    public static ConsumerProject Create(LocalPackageFixture pkg, string specYaml)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kiota-msbuild-tests", Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        var project = new ConsumerProject(dir);

        File.WriteAllText(project.SpecPath, specYaml);

        File.WriteAllText(Path.Combine(dir, "nuget.config"), $"""
            <?xml version="1.0" encoding="utf-8"?>
            <configuration>
              <packageSources>
                <clear />
                <add key="local" value="{pkg.FeedPath}" />
                <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
              </packageSources>
            </configuration>
            """);

        File.WriteAllText(Path.Combine(dir, "Consumer.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <Nullable>enable</Nullable>
                <ImplicitUsings>enable</ImplicitUsings>
                <RootNamespace>Consumer</RootNamespace>

                <SpecFile>petstore.yaml</SpecFile>
                <GeneratedClientClassName>PetstoreClient</GeneratedClientClassName>
                <GeneratedClientNamespace>Consumer.Generated</GeneratedClientNamespace>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Kiota.MSBuild" Version="{pkg.Version}" PrivateAssets="all" />
                <PackageReference Include="Microsoft.Kiota.Abstractions" Version="1.22.0" />
                <PackageReference Include="Microsoft.Kiota.Http.HttpClientLibrary" Version="1.22.0" />
                <PackageReference Include="Microsoft.Kiota.Serialization.Json" Version="1.22.0" />
              </ItemGroup>
            </Project>
            """);

        return project;
    }

    /// <summary>Writes an additional source file into the consumer project.</summary>
    public void AddSource(string fileName, string contents) =>
        File.WriteAllText(Path.Combine(Directory, fileName), contents);

    /// <summary>Overwrites the OpenAPI spec, bumping its timestamp so the build picks up the change.</summary>
    public void ReplaceSpec(string specYaml)
    {
        File.WriteAllText(SpecPath, specYaml);
        File.SetLastWriteTimeUtc(SpecPath, DateTime.UtcNow);
    }

    public void Delete()
    {
        try
        {
            if (System.IO.Directory.Exists(Directory))
                System.IO.Directory.Delete(Directory, recursive: true);
        }
        catch
        {
            // best-effort cleanup of the temp consumer directory
        }
    }
}
