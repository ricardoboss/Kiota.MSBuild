using System.Diagnostics;

namespace Kiota.MSBuild.Tests;

internal static class ProcessRunner
{
    /// <summary>
    /// Runs a process to completion and returns its exit code together with the combined
    /// stdout/stderr output. Pass <paramref name="nugetPackages"/> to redirect the NuGet
    /// global-packages folder (used to isolate consumer restores); omit it to use the
    /// machine default.
    /// </summary>
    public static (int ExitCode, string Output) Run(string workingDir, string fileName, string arguments, string? nugetPackages = null)
    {
        var psi = new ProcessStartInfo(fileName, arguments)
        {
            WorkingDirectory = workingDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            Environment =
            {
                ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1",
                ["DOTNET_NOLOGO"] = "1",
            },
        };

        if (!string.IsNullOrEmpty(nugetPackages))
            psi.Environment["NUGET_PACKAGES"] = nugetPackages;

        using var process = Process.Start(psi)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        var output = string.IsNullOrWhiteSpace(stderr) ? stdout : $"{stdout}\n{stderr}";
        return (process.ExitCode, output);
    }
}
