using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Preview;

/// <summary>What fzf shows in the preview when the shell cannot be started: the text of Go's <c>os/exec</c> error.</summary>
internal static class FzfPreviewStartFailure
{
    /// <summary>
    /// The text: the runner's own reason, such as <c>exec: "NAME": executable file not found in $PATH</c>, but off Windows
    /// <c>fork/exec PATH: REASON</c> for a shell given as a path, which Go starts without looking first (measured on fzf 0.76.0 for
    /// Linux 2026-12-21, for Windows 2026-12-24).
    /// </summary>
    /// <param name="shell">The shell.</param>
    /// <param name="reason">Why the shell did not start: Go's words, or .NET's, which end with the system's own reason.</param>
    /// <returns>The text.</returns>
    public static string TextOf(FzfShell shell, string reason)
    {
        if (shell.Platform == FzfPlatform.Windows || !shell.Program.Contains('/', StringComparison.Ordinal))
        {
            return reason;
        }

        // The system does not say that a directory is one when it is asked to run it.
        string systemReason = After("'. ", After(": ", reason)).ToLowerInvariant();
        return $"fork/exec {shell.Program}: {(systemReason == "is a directory" ? "permission denied" : systemReason)}";
    }

    private static string After(string separator, string text)
    {
        int start = text.LastIndexOf(separator, StringComparison.Ordinal);
        return start < 0 ? text : text[(start + separator.Length)..];
    }
}
