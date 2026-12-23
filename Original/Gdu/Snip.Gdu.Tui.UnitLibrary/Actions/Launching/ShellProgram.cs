using Snip.Gdu.Tui.Processes;

namespace Snip.Gdu.Tui.Actions.Launching;

/// <summary>Chooses the shell of the b key, as gdu's <c>getShellBin</c>.</summary>
/// <param name="Name">A name looked up in <c>PATH</c>, or a path.</param>
/// <param name="Refusal">Why it is not started, in Go's words, or <see langword="null"/>.</param>
internal sealed record ShellProgram(string Name, string? Refusal)
{
    /// <summary>
    /// Takes <c>--shell</c>, else <c>SHELL</c> (<c>COMSPEC</c> on Windows), else the system's usual shell. A variable that is set
    /// but empty names no shell. A relative path is refused, where gdu starts what it finds there in the listed directory (ADR-0312).
    /// </summary>
    /// <param name="option">What <c>--shell</c> gives, empty for nothing.</param>
    /// <param name="readVariable">Reads an environment variable.</param>
    /// <param name="isWindows">Whether to follow Windows.</param>
    public static ShellProgram Choose(string option, Func<string, string?> readVariable, bool isWindows)
    {
        string name = option.Length > 0 ? option : isWindows
            ? readVariable("COMSPEC") ?? @"C:\WINDOWS\System32\cmd.exe"
            : readVariable("SHELL") ?? "/bin/bash";
        return new ShellProgram(name, RefusalOf(name, isWindows));
    }

    private static string? RefusalOf(string name, bool isWindows)
    {
        if (name.Length == 0)
        {
            return "exec: no command";
        }

        bool isPath = name.Contains('/') || (isWindows && name.AsSpan().ContainsAny('\\', ':'));
        return isPath && !AbsolutePath.Is(name, isWindows) ? $"exec: \"{name}\": cannot run executable found relative to current directory" : null;
    }
}
