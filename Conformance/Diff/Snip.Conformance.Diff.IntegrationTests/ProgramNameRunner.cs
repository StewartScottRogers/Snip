using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Diff;

// GNU diff starts its messages with the path it was run by. The tests run the pinned binary by its full path, so that path is put
// back to the plain name "diff", which is what a shell that finds diff on its search path gives it and what snip writes.
internal sealed partial class ProgramNameRunner(string upstreamPath) : IProcessRunner
{
    private readonly ChildProcessRunner runner = new();

    public async Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
    {
        ProcessResult result = await runner.RunAsync(command, cancellation).ConfigureAwait(false);
        if (command.ExecutablePath != upstreamPath)
        {
            return result;
        }

        // Latin-1 keeps every byte as it was.
        string error = ProgramPath().Replace(Encoding.Latin1.GetString(result.StandardError.Span), "diff");
        return result with { StandardError = Encoding.Latin1.GetBytes(error) };
    }

    [GeneratedRegex(@"(?<=^|')[^\n':]*[/\\]diff(\.exe)?(?=:| --help'|'\r?$)", RegexOptions.Multiline)]
    private static partial Regex ProgramPath();
}
