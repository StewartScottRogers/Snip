using System.Text;
using Snip.Fzf.Process.Running;
using Snip.SideEffects;

namespace Snip.Fzf;

/// <summary>
/// <c>become</c> of a finder in a popup: the command must run in the terminal the popup covers, so the finder inside writes it
/// to the file beside its script and exits 126, and the <c>snip</c> outside runs it (fzf 0.76.0's <c>--proxy-script</c>, MIT).
/// </summary>
internal static class FzfPopupBecome
{
    /// <summary>The option, followed by the script's path, that the popup's script gives the finder it starts.</summary>
    public const string ScriptOption = "--proxy-script";

    /// <summary>The exit code by which the finder in the popup says that the file holds a command.</summary>
    public const int ExitCode = 126;

    /// <summary>Gives the file the command goes to, which the <c>snip</c> outside creates before the popup opens.</summary>
    /// <param name="scriptPath">The popup's script.</param>
    /// <returns>The file.</returns>
    public static string FileFor(string scriptPath) => scriptPath + ".become";

    /// <summary>Reads a command the finder in the popup wrote.</summary>
    /// <param name="written">The file's bytes.</param>
    /// <returns>The command as <c>become</c> runs it, or <see langword="null"/> when the file holds none.</returns>
    public static FzfProcessRequest? Read(byte[] written)
    {
        // NUL ends no argument or variable: a program's arguments and environment cannot hold one.
        string[] records = Encoding.UTF8.GetString(written).Split('\0');
        if (records.Length < 2 || !int.TryParse(records[1], out int count) || count < 0 || count > records.Length - 2)
        {
            return null;
        }

        return new FzfProcessRequest(new FzfCommandLine(records[0], records[2..(2 + count)], null, false))
        {
            Environment = [.. records.Skip(2 + count).Select(Variable)],
            StandardInputMode = FzfInputMode.Terminal,
            StandardOutput = FzfOutputMode.Inherit,
            StandardError = FzfOutputMode.Inherit,
            ReplacesFinder = true,
        };
    }

    /// <summary>
    /// The runner of the finder in the popup: it runs every command but <c>become</c>'s, which it writes to <paramref name="file"/>
    /// instead. The file must exist: this creates none.
    /// </summary>
    /// <param name="runner">What runs the other commands.</param>
    /// <param name="file">Where <c>become</c>'s command goes.</param>
    public sealed class Runner(IFzfProcessRunner runner, string file) : IFzfProcessRunner
    {
        /// <inheritdoc/>
        public async Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken)
        {
            // Only become hands the finder's own output and error to its command.
            if (request.StandardOutput != FzfOutputMode.Inherit || request.StandardError != FzfOutputMode.Inherit)
            {
                return await runner.RunAsync(request, cancellationToken).ConfigureAwait(false);
            }

            if (SideEffectGate.FindFileWriteRefusal(file) is { } refusal)
            {
                return FzfProcessResult.NotStarted(refusal);
            }

            string[] records =
            [
                request.CommandLine.Program,
                request.CommandLine.Arguments.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
                .. request.CommandLine.Arguments,
                .. request.Environment.Select(variable => variable.Key + "=" + variable.Value),
            ];
            await using FileStream stream = new(file, FileMode.Truncate, FileAccess.Write);
            await stream.WriteAsync(Encoding.UTF8.GetBytes(string.Join('\0', records)), cancellationToken).ConfigureAwait(false);
            return FzfProcessResult.Exited(ExitCode);
        }
    }

    private static KeyValuePair<string, string> Variable(string record)
    {
        string[] pair = record.Split('=', 2);
        return KeyValuePair.Create(pair[0], string.Concat(pair.Skip(1)));
    }
}
