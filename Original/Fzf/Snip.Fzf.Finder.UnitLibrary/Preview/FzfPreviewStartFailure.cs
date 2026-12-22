using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Preview;

/// <summary>What fzf shows in the preview when the shell cannot be started: the text of Go's <c>os/exec</c> error.</summary>
internal static class FzfPreviewStartFailure
{
    /// <summary>
    /// The text: <c>exec: "NAME": executable file not found in $PATH</c> for a shell looked up on the path, or
    /// <c>fork/exec PATH: REASON</c> (both measured on fzf 0.76.0 for Linux, 2026-12-21). On Windows Go looks every program up
    /// itself and names <c>%PATH%</c> (from Go's source, not measured).
    /// </summary>
    /// <param name="shell">The shell.</param>
    /// <param name="reason">Why .NET says the shell did not start, which ends with the system's own reason.</param>
    /// <returns>The text.</returns>
    public static string TextOf(FzfShell shell, string reason)
    {
        if (shell.Platform == FzfPlatform.Windows)
        {
            return $"exec: \"{shell.Program}\": executable file not found in %PATH%";
        }

        if (!shell.Program.Contains('/', StringComparison.Ordinal))
        {
            return $"exec: \"{shell.Program}\": executable file not found in $PATH";
        }

        const string BeforeSystemReason = "'. ";
        int start = reason.LastIndexOf(BeforeSystemReason, StringComparison.Ordinal);
        string systemReason = start < 0 ? reason : reason[(start + BeforeSystemReason.Length)..];
        return $"fork/exec {shell.Program}: {systemReason.ToLowerInvariant()}";
    }
}
