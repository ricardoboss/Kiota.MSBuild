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
    /// <remarks>
    /// A redirected packages folder is the process's CLI home as well. The CLI home remembers where
    /// <c>dotnet tool restore</c> put a tool, and a later restore doesn't correct that when the folder
    /// is gone. In the user's own home, that would break the restored kiota version for every project
    /// on the machine as soon as the throwaway folder is deleted.
    /// </remarks>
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
        {
            psi.Environment["NUGET_PACKAGES"] = nugetPackages;
            psi.Environment["DOTNET_CLI_HOME"] = nugetPackages;

            // A new CLI home counts as the first use of the SDK. Skip what that would change on the machine.
            psi.Environment["DOTNET_SKIP_WORKLOAD_INTEGRITY_CHECK"] = "1";
            psi.Environment["DOTNET_GENERATE_ASPNET_CERTIFICATE"] = "0";
            psi.Environment["DOTNET_ADD_GLOBAL_TOOLS_TO_PATH"] = "0";
        }

        using var process = Process.Start(psi)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        var output = string.IsNullOrWhiteSpace(stderr) ? stdout : $"{stdout}\n{stderr}";
        return (process.ExitCode, output);
    }
}
