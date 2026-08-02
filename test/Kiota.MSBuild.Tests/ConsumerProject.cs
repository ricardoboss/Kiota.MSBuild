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

    /// <param name="specifyNamespace">
    /// When <see langword="false"/>, <c>GeneratedClientNamespace</c> is left out of the project so
    /// the package's own default is exercised.
    /// </param>
    /// <param name="root">
    /// Directory to create the project under. Defaults to a fresh temp directory; pass one to
    /// control what lies <em>above</em> the project (e.g. an ancestor tool manifest).
    /// </param>
    /// <param name="pinToolManifest">
    /// Pins <c>KiotaToolManifest</c> to the project's own <c>.config</c> folder. The manifest is
    /// otherwise searched for at and above the project, which would make any assertion about
    /// bootstrapping depend on whether the machine happens to have a manifest somewhere above the
    /// temp directory. Pass <see langword="false"/> to exercise that search.
    /// </param>
    public static ConsumerProject Create(LocalPackageFixture pkg, string specYaml,
        bool specifyNamespace = true, string? root = null, bool pinToolManifest = false)
    {
        var dir = root is null
            ? Path.Combine(Path.GetTempPath(), "kiota-msbuild-tests", Guid.NewGuid().ToString("N"))
            : Path.Combine(root, "consumer");
        System.IO.Directory.CreateDirectory(dir);
        var project = new ConsumerProject(dir);

        var namespaceProperty = specifyNamespace
            ? "<GeneratedClientNamespace>Consumer.Generated</GeneratedClientNamespace>"
            : "<!-- deliberately unset: exercises the package default -->";

        var toolManifestProperty = pinToolManifest
            ? @"<KiotaToolManifest>$(MSBuildProjectDirectory)\.config\dotnet-tools.json</KiotaToolManifest>"
            : "<!-- deliberately unset: exercises the manifest search -->";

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
                {namespaceProperty}
                {toolManifestProperty}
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
