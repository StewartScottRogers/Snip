namespace Snip.Ripgrep.Printer.Colours;

/// <summary>The values rg 16.0.0 reads from the system for <c>{host}</c> and <c>{wslprefix}</c>.</summary>
public static class HyperlinkEnvironment
{
    /// <summary><c>{wslprefix}</c>: <c>wsl$/</c> and <c>WSL_DISTRO_NAME</c> on Unix when it is set, otherwise empty.</summary>
    /// <param name="readVariable">Reads an environment variable, returning <see langword="null"/> when it is unset.</param>
    /// <param name="isWindows">Whether the process runs on Windows, where the prefix is always empty.</param>
    /// <returns>The prefix.</returns>
    public static string WslPrefix(Func<string, string?> readVariable, bool isWindows)
    {
        string? distribution = isWindows ? null : readVariable("WSL_DISTRO_NAME");
        return distribution is null ? string.Empty : $"wsl$/{distribution}";
    }

    /// <summary>
    /// <c>{host}</c>: the output of the <c>--hostname-bin</c> program with leading and trailing whitespace removed,
    /// or the system's hostname when there is no program, it failed, or it printed only whitespace.
    /// </summary>
    /// <param name="hostnameProgramOutput">What the <c>--hostname-bin</c> program printed, or <see langword="null"/> when none ran or it failed.</param>
    /// <param name="systemHostname">The system's hostname.</param>
    /// <returns>The hostname.</returns>
    public static string Host(string? hostnameProgramOutput, string systemHostname)
    {
        string trimmed = hostnameProgramOutput?.Trim() ?? string.Empty;
        return trimmed.Length == 0 ? systemHostname : trimmed;
    }
}
