namespace Snip.Fzf.Process.Running;

/// <summary>A program and the arguments fzf starts it with.</summary>
/// <param name="Program">The program to start, as fzf names it (found on <c>PATH</c> when it has no directory).</param>
/// <param name="Arguments">The arguments, each passed as one word; empty when <paramref name="RawArguments"/> is set.</param>
/// <param name="RawArguments">
/// On Windows with <c>cmd</c>, the command line after the program exactly as fzf writes it
/// (<c>/s/c "command"</c>), passed unquoted; otherwise <see langword="null"/>.
/// </param>
/// <param name="NewProcessGroup">
/// Whether fzf starts the child in a process group of its own (<c>Setpgid</c> on Unix,
/// <c>CREATE_NEW_PROCESS_GROUP</c> on Windows), so cancelling it reaches its children too. On Windows cancelling a child
/// without a group ends the child alone.
/// </param>
public sealed record FzfCommandLine(string Program, IReadOnlyList<string> Arguments, string? RawArguments, bool NewProcessGroup)
{
    /// <summary>A program started with each of <paramref name="arguments"/> as one word, in fzf's process group.</summary>
    /// <param name="program">The program to start.</param>
    /// <param name="arguments">Its arguments.</param>
    /// <returns>The command line.</returns>
    public static FzfCommandLine Of(string program, params string[] arguments) => new(program, arguments, null, false);
}
