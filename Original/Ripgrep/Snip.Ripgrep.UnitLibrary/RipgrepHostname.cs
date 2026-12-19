using System.Net;
using System.Text;
using Snip.Ripgrep.Printer.Colours;
using Snip.Ripgrep.Searcher.Preprocessing;

namespace Snip.Ripgrep;

/// <summary>
/// Finds the hostname a hyperlink's <c>{host}</c> is filled with, as rg 16.0.0 does: the <c>--hostname-bin</c> program, run with no
/// arguments through the child-process seam, gives it as its output with surrounding whitespace removed; when there is no program,
/// or it cannot be found or started, fails, prints something other than UTF-8 or only whitespace, the system's hostname is used.
/// </summary>
/// <param name="starter">Starts the program.</param>
/// <param name="resolver">Finds the program as rg's <c>resolve_binary</c> does.</param>
/// <param name="systemHostname">Reads the system's hostname.</param>
public sealed class RipgrepHostname(IChildProcessStarter starter, ExecutableResolver resolver, Func<string> systemHostname)
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>A hostname finder that starts real processes and reads the system's hostname (<see cref="Dns.GetHostName"/>, which asks no server).</summary>
    /// <returns>The finder.</returns>
    public static RipgrepHostname ForCurrentProcess() => new(new SystemChildProcessStarter(), ExecutableResolver.ForCurrentProcess(), Dns.GetHostName);

    /// <summary>The hostname.</summary>
    /// <param name="hostnameProgram">The <c>--hostname-bin</c> value, or <see langword="null"/> when it was not given.</param>
    /// <returns>The hostname.</returns>
    public string Find(string? hostnameProgram) =>
        HyperlinkEnvironment.Host(hostnameProgram is null ? null : RunProgram(hostnameProgram), systemHostname());

    private string? RunProgram(string program)
    {
        string? resolved = resolver.Resolve(program).Program;
        if (resolved is null)
        {
            return null;
        }

        try
        {
            using IChildProcess process = starter.Start(new ChildProcessCommand(resolved, [], null));
            using MemoryStream output = new();
            process.StandardOutput.CopyTo(output);
            return process.CloseOutputAndWaitForExit() == 0 ? StrictUtf8.GetString(output.ToArray()) : null;
        }
        catch (Exception exception) when (exception is ChildProcessStartException or DecoderFallbackException)
        {
            return null;
        }
    }
}
