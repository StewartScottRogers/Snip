using System.Diagnostics;

namespace Snip.ProgramStart;

/// <summary>A program ready to start: one of the two is <see langword="null"/>.</summary>
/// <param name="WithProcess">What <c>Process.Start</c> is given, off Windows.</param>
/// <param name="WithWindowsSpawn">What <see cref="WindowsSpawn"/> is given, on Windows.</param>
public sealed record PreparedStart(ProcessStartInfo? WithProcess, WindowsSpawnRequest? WithWindowsSpawn)
{
    /// <summary>Gives the start with pipes for the streams named, and this process's own for the others.</summary>
    /// <param name="input">Whether the program reads a pipe.</param>
    /// <param name="output">Whether the program writes its output to a pipe.</param>
    /// <param name="error">Whether the program writes its errors to a pipe.</param>
    /// <returns>The start. A <see cref="ProcessStartInfo"/> is changed where it is.</returns>
    public PreparedStart Redirecting(bool input, bool output, bool error)
    {
        if (WithProcess is null)
        {
            return this with { WithWindowsSpawn = WithWindowsSpawn! with { RedirectsInput = input, RedirectsOutput = output, RedirectsError = error } };
        }

        WithProcess.UseShellExecute = false;
        WithProcess.RedirectStandardInput = input;
        WithProcess.RedirectStandardOutput = output;
        WithProcess.RedirectStandardError = error;
        return this;
    }

    /// <summary>Gives the start with a variable set for the program.</summary>
    /// <param name="name">The variable.</param>
    /// <param name="value">Its value.</param>
    /// <returns>The start. A <see cref="ProcessStartInfo"/> is changed where it is.</returns>
    public PreparedStart WithVariable(string name, string value)
    {
        if (WithProcess is null)
        {
            Dictionary<string, string> added = new(WithWindowsSpawn!.AddedVariables) { [name] = value };
            return this with { WithWindowsSpawn = WithWindowsSpawn with { AddedVariables = added } };
        }

        WithProcess.Environment[name] = value;
        return this;
    }
}
