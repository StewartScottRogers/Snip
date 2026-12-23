using Snip.Fzf.Options;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// The shell fzf runs <c>--preview</c>, <c>execute</c>, <c>become</c>, <c>reload</c>, <c>transform</c>
/// and <c>FZF_DEFAULT_COMMAND</c> through, translated from <c>NewExecutor</c>, <c>ExecCommand</c> and
/// <c>QuoteEntry</c> in fzf 0.76.0's <c>src/util/util_unix.go</c> and <c>src/util/util_windows.go</c> (MIT).
/// </summary>
/// <param name="Platform">The platform whose rules apply.</param>
/// <param name="Program">The shell program.</param>
/// <param name="Arguments">The arguments before the command: <c>-c</c>, <c>/s/c</c>, <c>-NoProfile -Command</c> or the rest of <c>--with-shell</c>.</param>
/// <param name="Kind">The kind of shell, from the program's file name.</param>
public sealed record FzfShell(FzfPlatform Platform, string Program, IReadOnlyList<string> Arguments, FzfShellKind Kind)
{
    /// <summary>
    /// Chooses the shell as fzf does. On Unix: the words of <paramref name="withShell"/> (split as
    /// go-shellwords does) when it has any and splits cleanly, else <c>$SHELL -c</c>, else <c>sh -c</c>.
    /// On Windows: the whitespace-separated fields of <paramref name="withShell"/> when it has any,
    /// else <c>$SHELL</c> or <c>cmd</c> with the default arguments of its kind.
    /// </summary>
    /// <param name="platform">The platform whose rules apply.</param>
    /// <param name="shellVariable">The value of <c>SHELL</c>, or <see langword="null"/> when it is not set.</param>
    /// <param name="withShell">The <c>--with-shell</c> value, empty when not given.</param>
    /// <returns>The shell.</returns>
    public static FzfShell Choose(FzfPlatform platform, string? shellVariable, string withShell)
    {
        ArgumentNullException.ThrowIfNull(withShell);
        return platform == FzfPlatform.Windows
            ? ChooseOnWindows(shellVariable ?? string.Empty, withShell)
            : ChooseOnUnix(shellVariable ?? string.Empty, withShell);
    }

    /// <summary>Quotes <paramref name="entry"/> for this shell, as fzf quotes a placeholder's text.</summary>
    /// <param name="entry">The text to insert into a command.</param>
    /// <returns>The quoted text.</returns>
    public string Quote(string entry) => FzfShellQuoting.Quote(Kind, entry);

    /// <summary>
    /// The command line fzf starts to run <paramref name="command"/>. <paramref name="ownProcessGroup"/>
    /// is fzf's <c>setpgid</c>: true for previews, background transforms, <c>reload</c> and
    /// <c>FZF_DEFAULT_COMMAND</c>, false for <c>execute</c>, <c>execute-silent</c> and <c>become</c>.
    /// On Windows only <c>pwsh</c>, Nushell and unrecognised shells get a group of their own, and
    /// <c>pwsh</c> then also gets <c>-NonInteractive</c> first, so that Ctrl-Break ends it.
    /// </summary>
    /// <param name="command">The command, its placeholders already replaced.</param>
    /// <param name="ownProcessGroup">Whether fzf asks for a process group of the child's own.</param>
    /// <returns>The command line.</returns>
    public FzfCommandLine CommandLineFor(string command, bool ownProcessGroup)
    {
        ArgumentNullException.ThrowIfNull(command);
        return Platform == FzfPlatform.Unix
            ? new FzfCommandLine(Program, [.. Arguments, command], null, ownProcessGroup)
            : CommandLineOnWindows(command, ownProcessGroup);
    }

    /// <summary>
    /// On Windows, a shell program written with <c>/</c> (an MSYS or Cygwin path such as
    /// <c>/usr/bin/bash</c>) is turned into a Windows path by running <c>cygpath -w</c> on it, as fzf
    /// does before its first command; when <c>cygpath</c> cannot start or fails, the program stays as
    /// it is. Elsewhere the shell is returned unchanged.
    /// </summary>
    /// <param name="runner">Runs <c>cygpath</c>.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>The shell with its program resolved.</returns>
    public async Task<FzfShell> WithWindowsProgramPathAsync(IFzfProcessRunner runner, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(runner);
        if (Platform != FzfPlatform.Windows || !Program.Contains('/', StringComparison.Ordinal))
        {
            return this;
        }

        FzfProcessRequest request = new(FzfCommandLine.Of("cygpath", "-w", Program)) { StandardError = FzfOutputMode.Inherit };
        FzfProcessResult result = await runner.RunAsync(request, cancellationToken).ConfigureAwait(false);
        return result.Succeeded ? this with { Program = result.StandardOutputText.Trim('\n') } : this;
    }

    private static FzfShell ChooseOnUnix(string shellVariable, string withShell)
    {
        IReadOnlyList<string> words = FzfShellWordsParser.Parse(withShell, skipsComments: false) ?? [];
        if (words.Count > 0)
        {
            return new FzfShell(FzfPlatform.Unix, words[0], [.. words.Skip(1)], UnixKindOf(words[0]));
        }

        string program = shellVariable.Length > 0 ? shellVariable : "sh";
        return new FzfShell(FzfPlatform.Unix, program, ["-c"], UnixKindOf(program));
    }

    private static FzfShellKind UnixKindOf(string program) => program[(program.LastIndexOf('/') + 1)..] switch
    {
        "fish" => FzfShellKind.Fish,
        "nu" => FzfShellKind.Nushell,
        _ => FzfShellKind.Posix,
    };

    private FzfCommandLine CommandLineOnWindows(string command, bool ownProcessGroup)
    {
        bool newProcessGroup = ownProcessGroup && GetsOwnProcessGroupOnWindows(Kind);
        if (Kind == FzfShellKind.Cmd)
        {
            return new FzfCommandLine(Program, [], $"{string.Join(' ', Arguments)} \"{command}\"", newProcessGroup);
        }

        IReadOnlyList<string> arguments = ownProcessGroup && Kind == FzfShellKind.Pwsh ? ["-NonInteractive", .. Arguments] : Arguments;
        return new FzfCommandLine(Program, [.. arguments, command], null, newProcessGroup);
    }

    private static bool GetsOwnProcessGroupOnWindows(FzfShellKind kind) =>
        kind is FzfShellKind.Pwsh or FzfShellKind.Posix or FzfShellKind.Nushell;

    private static FzfShell ChooseOnWindows(string shellVariable, string withShell)
    {
        string[] fields = withShell.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        string program = fields.Length > 0 ? fields[0] : shellVariable.Length > 0 ? shellVariable : "cmd";
        (FzfShellKind kind, string[] defaultArguments) = WindowsKindOf(WindowsBaseName(program));
        IReadOnlyList<string> arguments = fields.Length > 0 ? fields[1..] : defaultArguments;
        return new FzfShell(FzfPlatform.Windows, program, arguments, kind);
    }

    private static (FzfShellKind Kind, string[] DefaultArguments) WindowsKindOf(string baseName)
    {
        if (baseName.StartsWith("cmd", StringComparison.Ordinal))
        {
            return (FzfShellKind.Cmd, ["/s/c"]);
        }

        if (baseName.StartsWith("pwsh", StringComparison.Ordinal))
        {
            return (FzfShellKind.Pwsh, ["-NoProfile", "-Command"]);
        }

        if (baseName.StartsWith("powershell", StringComparison.Ordinal))
        {
            return (FzfShellKind.WindowsPowerShell, ["-NoProfile", "-Command"]);
        }

        string lowerName = baseName.ToLowerInvariant();
        bool isNushell = (lowerName.EndsWith(".exe", StringComparison.Ordinal) ? lowerName[..^4] : lowerName) == "nu";
        return (isNushell ? FzfShellKind.Nushell : FzfShellKind.Posix, ["-c"]);
    }

    /// <summary>Go's <c>filepath.Base</c> on Windows, for a path with no UNC volume: the last element after <c>\</c>, <c>/</c> or a drive's colon.</summary>
    private static string WindowsBaseName(string path)
    {
        string trimmed = path.TrimEnd('\\', '/');
        if (trimmed.Length >= 2 && trimmed[1] == ':' && char.IsAsciiLetter(trimmed[0]))
        {
            trimmed = trimmed[2..];
        }

        string baseName = trimmed[(trimmed.LastIndexOfAny(['\\', '/']) + 1)..];
        return baseName.Length == 0 ? "\\" : baseName;
    }
}
