using System.Diagnostics;
using System.Text;

namespace VibeShootoutGemini;

public static class GitHelper
{
    public static string GetWorkingDiff(string repoPath)
    {
        if (string.IsNullOrWhiteSpace(repoPath) || !Directory.Exists(repoPath))
            throw new DirectoryNotFoundException($"Repo path not found: {repoPath}");

        var psi = new ProcessStartInfo
        {
            FileName = "git",
            Arguments = "diff",
            WorkingDirectory = repoPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var proc = Process.Start(psi)!;
        var stdout = proc.StandardOutput.ReadToEnd();
        var stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit();
        if (proc.ExitCode != 0)
            throw new Exception($"git diff failed: {stderr}");

        return stdout;
    }
}
