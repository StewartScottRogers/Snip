using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Takes out of what a program wrote to a terminal what depends on how long it ran: every progress line of a scan, which is written
/// only at each tenth of a second, and of the line for reading or writing an export, which is always written, all but the first.
/// </summary>
/// <param name="runner">Runs the program.</param>
internal sealed partial class UntimedProgressRunner(IProcessRunner runner) : IProcessRunner
{
    /// <inheritdoc />
    public async Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
    {
        ProcessResult result = await runner.RunAsync(command, cancellation).ConfigureAwait(false);
        string written = Encoding.Latin1.GetString(result.StandardOutput.Span);
        string untimed = LaterExportLines().Replace(ScanLines().Replace(written, string.Empty), "${first}");
        return result with { StandardOutput = Encoding.Latin1.GetBytes(untimed) };
    }

    // The spinner is three Latin-1 characters here, one of them a no-break space, which \s matches.
    [GeneratedRegex(@"\r( {100}|\x1B\[2K)\r [^ ]+ (Scanning\.\.\. Total items: |Calculating disk usage\.\.\.)[^\r]*")]
    private static partial Regex ScanLines();

    [GeneratedRegex(@"(?<first>\r( {40}|\x1B\[2K)\r [^ ]+ (Reading analysis from|Writing output) file\.\.\.)(\r( {40}|\x1B\[2K)\r [^ ]+ (Reading analysis from|Writing output) file\.\.\.)+")]
    private static partial Regex LaterExportLines();
}
