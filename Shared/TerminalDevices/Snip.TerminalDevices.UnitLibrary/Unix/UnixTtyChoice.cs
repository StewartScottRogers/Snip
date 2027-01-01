namespace Snip.TerminalDevices.Unix;

/// <summary>Which terminal device to open, as fzf 0.76.0's <c>openTty</c> chooses it (<c>src/tui/light_unix.go</c>, MIT).</summary>
internal static class UnixTtyChoice
{
    /// <summary>The process's controlling terminal.</summary>
    public const string DevTty = "/dev/tty";

    /// <summary>
    /// The device named when it is <c>/dev/tty</c> or a terminal; else the terminal standard error is on; else <c>/dev/tty</c>.
    /// So a name that is a plain file is never written to.
    /// </summary>
    /// <param name="named">The device asked for; empty to look at standard error first.</param>
    /// <param name="isTerminal">Whether a path names a terminal.</param>
    /// <param name="ofStandardError">The device of the terminal standard error is on, or null when it is on none.</param>
    /// <returns>The device to open.</returns>
    public static string Choose(string named, Func<string, bool> isTerminal, Func<string?> ofStandardError) =>
        named == DevTty || (named.Length > 0 && isTerminal(named)) ? named : ofStandardError() ?? DevTty;
}
