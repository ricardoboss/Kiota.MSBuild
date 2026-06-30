using System.Diagnostics;

namespace Kiota.MSBuild.Tests;

internal static class ProcessRunner
{
    /// <summary>
    /// Runs a process to completion with an isolated NuGet global-packages folder and
    /// returns its exit code together with the combined stdout/stderr output.
    /// </summary>
    public static (int ExitCode, string Output) Run(string workingDir, string fileName, string arguments, string nugetPackages)
    {
        var psi = new ProcessStartInfo(fileName, arguments)
        {
            WorkingDirectory = workingDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            Environment =
            {
                ["NUGET_PACKAGES"] = nugetPackages,
                ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1",
                ["DOTNET_NOLOGO"] = "1",
            },
        };

        using var process = Process.Start(psi)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        var output = string.IsNullOrWhiteSpace(stderr) ? stdout : $"{stdout}\n{stderr}";
        return (process.ExitCode, output);
    }
}
