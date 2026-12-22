namespace Snip.Fzf.Terminal.Platform.Windows;

/// <summary>The <c>SetConsoleMode</c> input flags used here; a mode read from a console may hold others.</summary>
[Flags]
internal enum ConsoleInputModes : uint
{
    /// <summary>No flag.</summary>
    None = 0,

    /// <summary><c>ENABLE_PROCESSED_INPUT</c>: ctrl-c is a signal, not a key.</summary>
    Processed = 0x0001,

    /// <summary><c>ENABLE_LINE_INPUT</c>.</summary>
    Line = 0x0002,

    /// <summary><c>ENABLE_ECHO_INPUT</c>.</summary>
    Echo = 0x0004,

    /// <summary><c>ENABLE_QUICK_EDIT_MODE</c>: the mouse selects text; off only when <see cref="Extended"/> is set without it.</summary>
    QuickEdit = 0x0040,

    /// <summary><c>ENABLE_EXTENDED_FLAGS</c>.</summary>
    Extended = 0x0080,

    /// <summary><c>ENABLE_VIRTUAL_TERMINAL_INPUT</c>: keys arrive as VT sequences.</summary>
    VirtualTerminal = 0x0200,
}
