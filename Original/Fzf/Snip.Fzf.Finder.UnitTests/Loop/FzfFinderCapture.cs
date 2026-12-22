namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// What fzf 0.76.0 wrote to its terminal until it left the alternate screen, recorded unchanged on 2026-12-21 with the
/// pinned release (96b2a980, linux_amd64) in WSL on a pseudo-terminal of 10 rows by 40 columns, in.txt holding
/// src/main.rs, src/lib.rs, README.md and src/map.rs:
/// <c>(sleep 1; printf m; sleep 0.3; printf a; sleep 0.5; printf '\033[A'; sleep 0.4; printf '\r') | script -q -e -O a.out
/// -c "stty rows 10 cols 40 -onlcr; export TERM=xterm-256color FZF_DEFAULT_OPTS=; ./fzf &lt; in.txt &gt; a.txt"</c>.
/// It exited 0 and a.txt held src/main.rs. Each literal starts where fzf starts a synchronized frame.
/// </summary>
internal static class FzfFinderCapture
{
    /// <summary>The query <c>ma</c> typed and Up pressed.</summary>
    public static ReadOnlySpan<byte> QueryThenUp =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[9A\u001b[G\u001b[K\r\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[1B\r                                        \r\u001b[9A\r\u001b[9B\r                                        \r\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[2A\r\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236msrc/main.rs\u001b[0m                          \u001b[40G \u001b[40G\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m src/lib.rs                           \u001b[40G \u001b[40G\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m README.md                            \u001b[40G \u001b[40G\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m src/map.rs                           \u001b[40G \u001b[40G\u001b[1A\r                                        \r\u001b[1A\r                                        \r\u001b[1A\r                                        \r\u001b[1A\r                                        \r\u001b[8B\r  \u001b[;38;5;144m4/4\u001b[;38;5;59m ─────────────────────────────────\u001b[0m \u001b[1B\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\r                                        \r\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1mm\u001b[4G\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[2A\r\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236msrc/\u001b[;1;38;5;151;48;5;236mm\u001b[;1;38;5;254;48;5;236map.rs\u001b[0m \u001b[1A\r\u001b[;38;5;236m▌\u001b[0m src/\u001b[;38;5;108mm\u001b[0main.rs\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m README.\u001b[;38;5;108mm\u001b[0md\u001b[1A\r                                        \r\u001b[4B\r  \u001b[;38;5;144m3/4\u001b[;38;5;59m ─────────────────────────────────\u001b[0m \u001b[1B\u001b[4G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\r                                        \r\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1mma\u001b[5G\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[2A\r\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236msrc/\u001b[;1;38;5;151;48;5;236mm\u001b[;1;38;5;254;48;5;236m\u001b[;1;38;5;151;48;5;236ma\u001b[;1;38;5;254;48;5;236mp.rs\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m src/\u001b[;38;5;108mm\u001b[0m\u001b[;38;5;108ma\u001b[0min.rs\u001b[1A\r                                        \r\u001b[3B\r  \u001b[;38;5;144m2/4\u001b[;38;5;59m ─────────────────────────────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[2A\r\u001b[;38;5;236m▌\u001b[0m src/\u001b[;38;5;108mm\u001b[0m\u001b[;38;5;108ma\u001b[0mp.rs\u001b[1A\r\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236msrc/\u001b[;1;38;5;151;48;5;236mm\u001b[;1;38;5;254;48;5;236m\u001b[;1;38;5;151;48;5;236ma\u001b[;1;38;5;254;48;5;236min.rs\u001b[3B\u001b[5G\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8;
}
