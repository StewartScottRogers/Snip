using System.Runtime.InteropServices;

namespace Snip.ProgramStart;

/// <summary>A program ready to start: one of the two is <see langword="null"/>.</summary>
/// <param name="WithUnixSpawn">What <see cref="UnixSpawn"/> is given, off Windows.</param>
/// <param name="WithWindowsSpawn">What <see cref="WindowsSpawn"/> is given, on Windows.</param>
public sealed record PreparedStart(UnixSpawnRequest? WithUnixSpawn, WindowsSpawnRequest? WithWindowsSpawn)
{
    /// <summary>Gives the start with pipes for the streams named, and this process's own for the others.</summary>
    /// <param name="input">Whether the program reads a pipe.</param>
    /// <param name="output">Whether the program writes its output to a pipe.</param>
    /// <param name="error">Whether the program writes its errors to a pipe.</param>
    /// <returns>The start.</returns>
    public PreparedStart Redirecting(bool input, bool output, bool error) =>
        WithUnixSpawn is null
            ? this with { WithWindowsSpawn = WithWindowsSpawn! with { RedirectsInput = input, RedirectsOutput = output, RedirectsError = error } }
            : this with { WithUnixSpawn = WithUnixSpawn with { RedirectsInput = input, RedirectsOutput = output, RedirectsError = error } };

    /// <summary>Gives the start with the handles the program gets for the streams that are not redirected.</summary>
    /// <param name="streams">Standard input, output and error; <see langword="null"/>, and one left out, is this process's own.</param>
    /// <returns>The start.</returns>
    public PreparedStart WithStreams(IReadOnlyList<SafeHandle?> streams) =>
        WithUnixSpawn is null
            ? this with { WithWindowsSpawn = WithWindowsSpawn! with { Streams = streams } }
            : this with { WithUnixSpawn = WithUnixSpawn with { Streams = streams } };

    /// <summary>Gives the start with a variable set for the program.</summary>
    /// <param name="name">The variable.</param>
    /// <param name="value">Its value.</param>
    /// <returns>The start.</returns>
    public PreparedStart WithVariable(string name, string value)
    {
        if (WithUnixSpawn is not null)
        {
            return this with { WithUnixSpawn = WithUnixSpawn.WithVariable(name, value) };
        }

        Dictionary<string, string> added = new(WithWindowsSpawn!.AddedVariables) { [name] = value };
        return this with { WithWindowsSpawn = WithWindowsSpawn with { AddedVariables = added } };
    }
}
