namespace Snip.Fzf.Terminal.UnitTests.Screen;

/// <summary>
/// The bytes fzf 0.76.0 wrote to its terminal for ADR-0161's three-line example, recorded unchanged.
/// Measured on 2026-12-18 with the pinned Linux release (fzf-0.76.0-linux_amd64, WSL Ubuntu) on a
/// pseudo-terminal, in.txt holding src/main.rs, src/lib.rs and README.md:
/// (sleep 1; printf 'ma'; sleep 0.5; printf '\r') | script -q -e -c "stty rows 10 cols 40 -onlcr;
/// TERM=xterm-256color FZF_DEFAULT_OPTS= ./fzf --no-color &lt; in.txt" /dev/null &gt; fzf-nocolor.bin
/// and the same without --no-color for <see cref="ThreeLineExampleColour"/>. Both runs exited 0.
/// Each literal below is split before ESC[?2026h, where fzf starts a synchronized frame.
/// </summary>
internal static class FzfCapturedOutput
{
    /// <summary>The 10-row, 40-column screen the captures were recorded on.</summary>
    public const int Rows = 10;

    /// <summary>The columns of the capture's screen.</summary>
    public const int Columns = 40;

    /// <summary>fzf --no-color: draws the list, takes the query "ma", accepts src/main.rs.</summary>
    public static ReadOnlySpan<byte> ThreeLineExampleNoColour =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[9A\u001b[G\u001b[K\r\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[9A\r\u001b[9B\r                                        \r\u001b[;1m>\u001b[0m \u001b[;1m\u001b[2A\r▌\u001b[0m \u001b[;1;7msrc/main.rs\u001b[0m                          \u001b[40G \u001b[40G\u001b[1A\r\u001b[;2m▌\u001b[0m src/lib.rs                           \u001b[40G \u001b[40G\u001b[1A\r\u001b[;2m▌\u001b[0m README.md                            \u001b[40G \u001b[40G\u001b[1A\r                                        \r\u001b[1A\r                                        \r\u001b[1A\r                                        \r\u001b[1A\r                                        \r\u001b[1A\r                                        \r\u001b[8B\r  3/3\u001b[;2m ─────────────────────────────────\u001b[0m \u001b[1B\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\r                                        \r\u001b[;1m>\u001b[0m \u001b[;1mma\u001b[5G\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[2A\r\u001b[;1m▌\u001b[0m \u001b[;1;7msrc/\u001b[;1;4;7mm\u001b[;1;7m\u001b[;1;4;7ma\u001b[;1;7min.rs\u001b[1A\r\u001b[0m                                        \r\u001b[1A\r                                        \r\u001b[3B\r  1/3\u001b[;2m ─────────────────────────────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l\u001b[?1049l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000l\u001b[?1002l\u001b[?1006l\u001b[?2004l\u001b[?25h\u001b[?7h\u001b[?2026lsrc/main.rs\n"u8;

    /// <summary>fzf with its default dark 256-colour theme, the same keys.</summary>
    public static ReadOnlySpan<byte> ThreeLineExampleColour =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[9A\u001b[G\u001b[K\r\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[9A\r\u001b[9B\r                                        \r\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[2A\r\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236msrc/main.rs\u001b[0m                          \u001b[40G \u001b[40G\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m src/lib.rs                           \u001b[40G \u001b[40G\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m README.md                            \u001b[40G \u001b[40G\u001b[1A\r                                        \r\u001b[1A\r                                        \r\u001b[1A\r                                        \r\u001b[1A\r                                        \r\u001b[1A\r                                        \r\u001b[8B\r  \u001b[;38;5;144m3/3\u001b[;38;5;59m ─────────────────────────────────\u001b[0m \u001b[1B\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\r                                        \r\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1mma\u001b[5G\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[2A\r\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236msrc/\u001b[;1;38;5;151;48;5;236mm\u001b[;1;38;5;254;48;5;236m\u001b[;1;38;5;151;48;5;236ma\u001b[;1;38;5;254;48;5;236min.rs\u001b[1A\r\u001b[0m                                        \r\u001b[1A\r                                        \r\u001b[3B\r  \u001b[;38;5;144m1/3\u001b[;38;5;59m ─────────────────────────────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l\u001b[?1049l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000l\u001b[?1002l\u001b[?1006l\u001b[?2004l\u001b[?25h\u001b[?7h\u001b[?2026lsrc/main.rs\n"u8;
}
