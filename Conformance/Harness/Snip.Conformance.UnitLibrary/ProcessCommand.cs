using System.Diagnostics;

namespace Snip.Conformance;

/// <summary>One program run: what to start, where, with which input and environment.</summary>
/// <param name="ExecutablePath">The program's absolute path.</param>
/// <param name="Arguments">Its arguments, each passed unchanged.</param>
/// <param name="WorkingDirectory">The directory it runs in.</param>
public sealed record ProcessCommand(string ExecutablePath, IReadOnlyList<string> Arguments, string WorkingDirectory)
{
    /// <summary>Gets the bytes written to standard input, which is then closed.</summary>
    public ReadOnlyMemory<byte> StandardInput { get; init; }

    /// <summary>Gets the environment variables to set, or to remove where the value is null; the rest are inherited.</summary>
    public IReadOnlyDictionary<string, string?> Environment { get; init; } = new Dictionary<string, string?>();

    internal ProcessStartInfo ToStartInfo()
    {
        ProcessStartInfo startInfo = new(ExecutablePath, Arguments)
        {
            WorkingDirectory = WorkingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach ((string name, string? value) in Environment)
        {
            startInfo.Environment.Remove(name);
            if (value is not null)
            {
                startInfo.Environment[name] = value;
            }
        }

        return startInfo;
    }
}
