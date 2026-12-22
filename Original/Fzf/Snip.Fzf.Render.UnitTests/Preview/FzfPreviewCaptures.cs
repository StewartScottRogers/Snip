namespace Snip.Fzf.Render.Preview;

/// <summary>
/// The bytes fzf 0.76.0 wrote to its terminal with a preview, recorded unchanged. Measured on 2026-12-21 with the pinned
/// fzf 0.76.0 (96b2a980, linux_amd64) in WSL on a pseudo-terminal of 40 columns, input <c>alpha 3</c> and <c>beta 2</c>
/// (the cursor on the first), Ctrl-C after 1.6 seconds:
/// <c>(sleep 1.6; printf '\003') | script -q -e -c "stty rows R cols 40 -onlcr; env -i PATH=/usr/bin:/bin SHELL=/bin/sh
/// TERM=xterm-256color FZF_DEFAULT_OPTS= ./fzf OPTIONS &lt; in.txt" /dev/null</c>. fzf keeps the alternate screen's last frame
/// when it leaves it, so replaying the bytes through <c>AnsiScreen</c> leaves the finder with its preview. Each literal is
/// split before <c>ESC[?2026h</c>, where fzf starts a synchronized frame.
/// </summary>
internal static class FzfPreviewCaptures
{
    /// <summary>10 rows: <c>--preview='cat ansi.txt'</c>, the lines of <see cref="AnsiLines"/>.</summary>
    public static ReadOnlySpan<byte> Ansi =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[9A\u001b[G\u001b[K\u001b[21G\u001b[;38;5;59m╭──────────────────╮\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G╰──────────────────╯\u001b[8A\u001b[23G\u001b[23G\u001b[0m                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[7A\u001b[23G\u001b[1A\r\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[9A\r\u001b[9B\r                    \r\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[2A\r\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236malpha 3\u001b[0m          \u001b[20G \u001b[20G\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m beta 2           \u001b[20G \u001b[20G\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[8B\r  \u001b[;38;5;144m2/2\u001b[;38;5;59m ─────────────\u001b[0m \u001b[1B\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[8A\u001b[23G\u001b[23G\u001b[;31mred \u001b[27G\u001b[;1;31;42mbold on gree\u001b[1B\u001b[23G\u001b[23G\u001b[0munder \u001b[29G\u001b[;4;38;5;200mpink under\u001b[1B\u001b[23G\u001b[23Gstill styled?\u001b[36G\u001b[0m\u001b[36G   \u001b[36G\u001b[1B\u001b[23G\u001b[23G\u001b[23G\u001b[;44mfill\u001b[27G            \u001b[39G\u001b[0m\u001b[39G\u001b[1B\u001b[23G\u001b[;44m\u001b[23G\u001b[0mrgb \u001b[27G\u001b[;38;2;1;2;3mx\u001b[28G\u001b[0m \u001b[29G\u001b[;7mrev\u001b[32G\u001b[0m \u001b[33G\u001b[;3;9mit\u001b[35G\u001b[0m\u001b[35G    \u001b[35G\u001b[1B\u001b[23G\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[7A\u001b[39G\u001b[;38;5;59m \u001b[1B\u001b[39G \u001b[1B\u001b[39G \u001b[1B\u001b[39G \u001b[1B\u001b[39G \u001b[1B\u001b[39G \u001b[1B\u001b[39G \u001b[1B\u001b[39G \u001b[1B\u001b[3G\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l\u001b[?1049l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000l\u001b[?1002l\u001b[?1006l\u001b[?2004l\u001b[?25h\u001b[?7h\u001b[?2026l"u8;

    /// <summary>8 rows: <c>--preview='cat long.txt' --preview-window=wrap</c>, the lines of <see cref="LongLines"/>.</summary>
    public static ReadOnlySpan<byte> Wrapped =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[7A\u001b[G\u001b[K\u001b[21G\u001b[;38;5;59m╭──────────────────╮\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G╰──────────────────╯\u001b[6A\u001b[23G\u001b[23G\u001b[0m                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[5A\u001b[23G\u001b[1A\r\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[7A\r\u001b[7B\r                    \r\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[2A\r\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236malpha 3\u001b[0m          \u001b[20G \u001b[20G\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m beta 2           \u001b[20G \u001b[20G\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[6B\r  \u001b[;38;5;144m2/2\u001b[;38;5;59m ─────────────\u001b[0m \u001b[1B\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6A\u001b[23G\u001b[23Gplain one\u001b[32G\u001b[32G       \u001b[32G\u001b[1B\u001b[23G\u001b[1A\u001b[35G\u001b[;1;38;5;148m\u001b[;7;38;5;144m1/12\u001b[1B\u001b[23G\u001b[23G\u001b[0mthe quick brown \u001b[39G\u001b[39G\u001b[1B\u001b[23G\u001b[2m↳ \u001b[0m\u001b[25Gfox jumps over\u001b[39G\u001b[39G\u001b[1B\u001b[23G\u001b[2m↳ \u001b[0m\u001b[25G the lazy dog\u001b[38G\u001b[38G \u001b[38G\u001b[1B\u001b[23G\u001b[23Gthree\u001b[28G\u001b[28G           \u001b[28G\u001b[1B\u001b[23G\u001b[23Gfour\u001b[27G\u001b[27G            \u001b[27G\u001b[5A\u001b[39G\u001b[;38;5;59m│\u001b[1B\u001b[39G│\u001b[1B\u001b[39G│\u001b[1B\u001b[39G \u001b[1B\u001b[39G \u001b[1B\u001b[39G \u001b[5A\u001b[35G\u001b[;1;38;5;148m\u001b[;7;38;5;144m1/12\u001b[6B\u001b[3G\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l\u001b[?1049l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000l\u001b[?1002l\u001b[?1006l\u001b[?2004l\u001b[?25h\u001b[?7h\u001b[?2026l"u8;

    /// <summary>8 rows: <c>--preview='cat long.txt' --preview-window=~2,+{2}+2</c>, the lines of <see cref="LongLines"/>.</summary>
    public static ReadOnlySpan<byte> HeaderAndFieldOffset =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[7A\u001b[G\u001b[K\u001b[21G\u001b[;38;5;59m╭──────────────────╮\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G╰──────────────────╯\u001b[6A\u001b[23G\u001b[23G\u001b[0m                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[5A\u001b[23G\u001b[1A\r\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[7A\r\u001b[7B\r                    \r\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[2A\r\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236malpha 3\u001b[0m          \u001b[20G \u001b[20G\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m beta 2           \u001b[20G \u001b[20G\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[6B\r  \u001b[;38;5;144m2/2\u001b[;38;5;59m ─────────────\u001b[0m \u001b[1B\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6A\u001b[23G\u001b[23Gplain one\u001b[32G\u001b[32G       \u001b[32G\u001b[1B\u001b[23G\u001b[1A\u001b[35G\u001b[;1;38;5;148m\u001b[;7;38;5;144m5/12\u001b[1B\u001b[23G\u001b[23G\u001b[0mthe quick brown \u001b[1B\u001b[23G\u001b[23G                \u001b[23G\u001b[23Gfive\u001b[27G\u001b[27G            \u001b[27G\u001b[1B\u001b[23G\u001b[23Gsix\u001b[26G\u001b[26G             \u001b[26G\u001b[1B\u001b[23G\u001b[23Gseven\u001b[28G\u001b[28G           \u001b[28G\u001b[1B\u001b[23G\u001b[23Geight\u001b[28G\u001b[28G           \u001b[28G\u001b[3A\u001b[39G\u001b[;38;5;59m \u001b[1B\u001b[39G│\u001b[1B\u001b[39G \u001b[1B\u001b[39G \u001b[5A\u001b[35G\u001b[;1;38;5;148m\u001b[;7;38;5;144m5/12\u001b[6B\u001b[3G\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l\u001b[?1049l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000l\u001b[?1002l\u001b[?1006l\u001b[?2004l\u001b[?25h\u001b[?7h\u001b[?2026l"u8;

    /// <summary>
    /// 8 rows, <c>--preview-window=wrap</c>, on a <c>printf</c> of <see cref="CarriageReturnLines"/>.
    /// </summary>
    public static ReadOnlySpan<byte> CarriageReturns =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[7A\u001b[G\u001b[K\u001b[21G\u001b[;38;5;59m╭──────────────────╮\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G│ \u001b[39G │\u001b[1B\u001b[21G╰──────────────────╯\u001b[6A\u001b[23G\u001b[23G\u001b[0m                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[5A\u001b[23G\u001b[1A\r\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[1B\r                    \r\u001b[7A\r\u001b[7B\r                    \r\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[2A\r\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236malpha 3\u001b[0m          \u001b[20G \u001b[20G\u001b[1A\r\u001b[;38;5;236m▌\u001b[0m beta 2           \u001b[20G \u001b[20G\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[1A\r                    \r\u001b[6B\r  \u001b[;38;5;144m2/2\u001b[;38;5;59m ─────────────\u001b[0m \u001b[1B\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6A\u001b[23G\u001b[23Gabcdefghijklmnop\u001b[39G\u001b[39G\u001b[1B\u001b[23G\u001b[2m↳ \u001b[0m\u001b[25G\u001b[2m␍\u001b[0mqr\u001b[28G\u001b[;31mst\u001b[2m␍\u001b[;31muvwxyzab\u001b[39G\u001b[0m\u001b[39G\u001b[1B\u001b[23G\u001b[;31m\u001b[2m↳ \u001b[;31m\u001b[25Gcdefghij\u001b[33G\u001b[0m\u001b[33G      \u001b[33G\u001b[1B\u001b[23G\u001b[23G\u001b[23G\u001b[;31mq\u001b[24G\u001b[0m\u001b[24G               \u001b[24G\u001b[1B\u001b[23G\u001b[23G                \u001b[23G\u001b[1B\u001b[23G                \u001b[23G\u001b[5A\u001b[39G\u001b[;38;5;59m \u001b[1B\u001b[39G \u001b[1B\u001b[39G \u001b[1B\u001b[39G \u001b[1B\u001b[39G \u001b[1B\u001b[39G \u001b[1B\u001b[3G\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[3G\u001b[?25h\u001b[?7h\u001b[?2026l\u001b[?1049l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000l\u001b[?1002l\u001b[?1006l\u001b[?2004l\u001b[?25h\u001b[?7h\u001b[?2026l"u8;

    /// <summary>Colours, attributes, a style that runs over a line end, a line filled by <c>ESC[K</c> and an RGB colour.</summary>
    public static string[] AnsiLines =>
    [
        "\u001b[31mred \u001b[1;42mbold on green\u001b[0m plain\n",
        "under \u001b[4;38;5;200mpink underlined text that goes on and on\n",
        "still styled?\u001b[0m\n",
        "\u001b[44mfill\u001b[K\u001b[0m\n",
        "rgb \u001b[38;2;1;2;3mx\u001b[39m \u001b[7mrev\u001b[m \u001b[3;9mit\n",
    ];

    /// <summary>Twelve lines, the second longer than the preview.</summary>
    public static string[] LongLines =>
    [
        "plain one\n", "the quick brown fox jumps over the lazy dog\n", "three\n", "four\n", "five\n", "six\n",
        "seven\n", "eight\n", "nine\n", "ten\n", "eleven\n", "twelve\n",
    ];

    /// <summary>Carriage returns at the start of a line and inside it, in and out of colour.</summary>
    public static string[] CarriageReturnLines => ["\r\rabcdefghijklmnop\rqr\u001b[31mst\ruvwxyzabcdefghij\n", "q\n"];
}
