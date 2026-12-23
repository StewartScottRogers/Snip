namespace Snip.StandardStreams;

/// <summary>
/// The terminal of MSYS2, Git Bash or Cygwin where it has no Windows console (<c>MSYS=disable_pcon</c>, or a version too old for
/// ConPTY). It gives a Windows program a named pipe, so <see cref="Console.IsOutputRedirected"/> is true there (ADR-0298).
/// </summary>
public static class MsysTerminal
{
    /// <summary>Tells whether a writer writes to the process's own standard output and that is such a terminal.</summary>
    /// <param name="writer">The writer.</param>
    /// <returns>
    /// <see langword="true"/> only for a <see cref="StreamWriter"/> over <see cref="ProcessStandardStreams.OpenOutputReportingGoneReader"/>,
    /// which the <c>snip</c> executable writes a redirected output through; never for a writer of the caller's own, and never off Windows.
    /// </returns>
    public static bool IsWrittenToBy(TextWriter writer) =>
        writer is StreamWriter { BaseStream: DescriptorStream stream }
        && stream.FindPipeName() is { } name
        && WindowsPipeName.IsMsysTerminal(name);
}
