namespace Snip.Fzf.Render.List;

/// <summary>
/// The bytes fzf 0.76.0 wrote to its terminal for two result lists, recorded unchanged. Measured on 2026-12-18 with the
/// pinned fzf 0.76.0 (96b2a980, linux_amd64) in WSL on a pseudo-terminal of 8 rows by 30 columns, keys <c>zeb</c>, Tab,
/// Ctrl-C (both runs exited 130):
/// <c>(sleep 1; printf 'zeb'; sleep 0.5; printf '\t'; sleep 1; printf '\003') | script -q -e -c "stty rows 8 cols 30 -onlcr;
/// env -i TERM=xterm-256color FZF_DEFAULT_OPTS= ./fzf [OPTIONS] &lt; in.txt" /dev/null</c>. fzf keeps the alternate
/// screen's last frame when it leaves it, so replaying the bytes through <c>AnsiScreen</c> leaves the list after Tab.
/// Each literal is split before <c>ESC[?2026h</c>, where fzf starts a synchronized frame.
/// </summary>
internal static class FzfListCaptures
{
    /// <summary>The rows of the captures' screen.</summary>
    public const int Rows = 8;

    /// <summary>The columns of the captures' screen.</summary>
    public const int Columns = 30;

    /// <summary>
    /// <c>--multi</c> on <c>zebra at the start</c>, <c>the zebra in the middle</c>, a line of 15 Japanese characters then
    /// <c> zebra</c>, and <c>no match here</c>: Tab marks the first result, which keeps the cursor.
    /// </summary>
    public static ReadOnlySpan<byte> Multi =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[7A\u001b[G\u001b[K\r\r                              \r\u001b[1B\r                              \r\u001b[1B\r                              \r\u001b[1B\r                              \r\u001b[1B\r                              \r\u001b[1B\r                              \r\u001b[1B\r                              \r\u001b[1B\r                              \r\u001b[7A\r\u001b[7B\r                              \r\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[2A\r\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236mzebra at the start\u001b[0m         \u001b[30G \u001b[30G\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m the zebra in the middle    \u001b[30G \u001b[30G\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m 日本語の文字列が右端で切·· \u001b[30G \u001b[30G\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m no match here              \u001b[30G \u001b[30G\u001b[1A\r                              \r\u001b[1A\r                              \r\u001b[6B\r  \u001b[;38;5;144m4/4 (0)\u001b[;38;5;59m ───────────────────\u001b[0m \u001b[1B\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\r                              \r\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1mzeb\u001b[6G\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[2A\r\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236m\u001b[;1;38;5;151;48;5;236mz\u001b[;1;38;5;254;48;5;236m\u001b[;1;38;5;151;48;5;236me\u001b[;1;38;5;254;48;5;236m\u001b[;1;38;5;151;48;5;236mb\u001b[;1;38;5;254;48;5;236mra at the start\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m ··列が右端で切れる行 \u001b[;38;5;108mz\u001b[0m\u001b[;38;5;108me\u001b[0m\u001b[;38;5;108mb\u001b[0mra\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m the \u001b[;38;5;108mz\u001b[0m\u001b[;38;5;108me\u001b[0m\u001b[;38;5;108mb\u001b[0mra in the middle   \u001b[1A\r                              \r\u001b[4B\r  \u001b[;38;5;144m3/4 (0)\u001b[;38;5;59m ───────────────────\u001b[0m \u001b[1B\u001b[6G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[2A\r\u001b[;1;38;5;161;48;5;236m▌\u001b[;38;5;168;48;5;236m┃\u001b[;1;38;5;254;48;5;236m\u001b[;1;38;5;151;48;5;236mz\u001b[;1;38;5;254;48;5;236m\u001b[;1;38;5;151;48;5;236me\u001b[;1;38;5;254;48;5;236m\u001b[;1;38;5;151;48;5;236mb\u001b[;1;38;5;254;48;5;236mra at the start\u001b[1B\r\u001b[0m  \u001b[;38;5;144m3/4 (1)\u001b[;38;5;59m ───────────────────\u001b[0m \u001b[1B\u001b[6G\u001b[?25h\u001b[?7h\u001b[?2026l\u001b[?1049l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000l\u001b[?1002l\u001b[?1006l\u001b[?2004l\u001b[?25h\u001b[?7h\u001b[?2026l"u8;

    /// <summary>
    /// <c>--multi --ansi --pointer=→ --marker=+ --layout=reverse-list --tabstop=4</c> on <c>short ESC[31mredESC[0m zebra</c>,
    /// <c>a TAB b TAB zebra</c>, a 95-character line with <c>zebra</c> at column 59, and <c>ESC[32mgreen zebraESC[0m</c>:
    /// Tab marks the first result and moves the cursor to the second.
    /// </summary>
    public static ReadOnlySpan<byte> Ansi =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[7A\u001b[G\u001b[K\r\r                              \r\u001b[1B\r                              \r\u001b[1B\r                              \r\u001b[1B\r                              \r\u001b[1B\r                              \r\u001b[1B\r                              \r\u001b[1B\r                              \r\u001b[1B\r                              \r\u001b[7A\r\u001b[7B\r                              \r\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[1A\r\u001b[0m  \u001b[;38;5;144m4/4 (0)\u001b[;38;5;59m ───────────────────\u001b[0m \u001b[1B\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[7A\r\u001b[;1;38;5;161;48;5;236m→\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236mshort \u001b[;1;31;48;5;236mred\u001b[;1;38;5;254;48;5;236m zebra\u001b[0m            \u001b[30G \u001b[30G\u001b[1B\r\u001b[;38;5;236m▌\u001b[0m a   b   zebra              \u001b[30G \u001b[30G\u001b[1B\r\u001b[;38;5;236m▌\u001b[0m a very long line of text ··\u001b[30G \u001b[30G\u001b[1B\r\u001b[;38;5;236m▌\u001b[0m \u001b[;32mgreen zebra\u001b[0m                \u001b[30G \u001b[30G\u001b[1B\r                              \r\u001b[1B\r                              \r\u001b[1B\r  \u001b[;38;5;144m4/4 (0)\u001b[;38;5;59m ───────────────────\u001b[0m \u001b[1B\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\r                              \r\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1mzeb\u001b[6G\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[7A\r\u001b[;1;38;5;161;48;5;236m→\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236ma   b   \u001b[;1;38;5;151;48;5;236mz\u001b[;1;38;5;254;48;5;236m\u001b[;1;38;5;151;48;5;236me\u001b[;1;38;5;254;48;5;236m\u001b[;1;38;5;151;48;5;236mb\u001b[;1;38;5;254;48;5;236mra\u001b[0m  \u001b[1B\r\u001b[;38;5;236m▌\u001b[0m \u001b[;32mgreen \u001b[0m\u001b[;38;5;108mzeb\u001b[0m\u001b[;32mra\u001b[0m  \u001b[1B\r\u001b[;38;5;236m▌\u001b[0m short \u001b[;31mred\u001b[0m \u001b[;38;5;108mzeb\u001b[0mra            \u001b[1B\r\u001b[;38;5;236m▌\u001b[0m ·· on until \u001b[;38;5;108mz\u001b[0m\u001b[;38;5;108me\u001b[0m\u001b[;38;5;108mb\u001b[0mra appears··\u001b[3B\r  \u001b[;38;5;144m4/4 (0)\u001b[;38;5;59m ───────────────────\u001b[0m \u001b[1B\u001b[6G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[7A\r\u001b[;38;5;236m▌\u001b[;38;5;168m+\u001b[0ma   b   \u001b[;38;5;108mz\u001b[0m\u001b[;38;5;108me\u001b[0m\u001b[;38;5;108mb\u001b[0mra\u001b[1B\r\u001b[;1;38;5;161;48;5;236m→\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236m\u001b[;1;32;48;5;236mgreen \u001b[;1;38;5;254;48;5;236m\u001b[;1;38;5;151;48;5;236mzeb\u001b[;1;38;5;254;48;5;236m\u001b[;1;32;48;5;236mra\u001b[5B\r\u001b[0m  \u001b[;38;5;144m4/4 (1)\u001b[;38;5;59m ───────────────────\u001b[0m \u001b[1B\u001b[6G\u001b[?25h\u001b[?7h\u001b[?2026l\u001b[?1049l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000l\u001b[?1002l\u001b[?1006l\u001b[?2004l\u001b[?25h\u001b[?7h\u001b[?2026l"u8;
}
