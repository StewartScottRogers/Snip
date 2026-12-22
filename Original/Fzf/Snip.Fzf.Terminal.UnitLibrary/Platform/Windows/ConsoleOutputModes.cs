namespace Snip.Fzf.Terminal.Platform.Windows;

/// <summary>The <c>SetConsoleMode</c> output flags used here; a mode read from a console may hold others.</summary>
[Flags]
internal enum ConsoleOutputModes : uint
{
    /// <summary>No flag.</summary>
    None = 0,

    /// <summary><c>ENABLE_PROCESSED_OUTPUT</c>: control characters act.</summary>
    Processed = 0x0001,

    /// <summary><c>ENABLE_WRAP_AT_EOL_OUTPUT</c>.</summary>
    WrapAtEndOfLine = 0x0002,

    /// <summary><c>ENABLE_VIRTUAL_TERMINAL_PROCESSING</c>: escape sequences act.</summary>
    VirtualTerminal = 0x0004,

    /// <summary><c>DISABLE_NEWLINE_AUTO_RETURN</c>: a line feed does not return the carriage.</summary>
    NoNewlineAutoReturn = 0x0008,
}
