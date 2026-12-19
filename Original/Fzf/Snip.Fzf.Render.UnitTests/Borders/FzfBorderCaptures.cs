namespace Snip.Fzf.Render.Borders;

/// <summary>
/// The bytes fzf 0.76.0 wrote to its terminal with a border, recorded unchanged up to where it leaves the alternate
/// screen. Measured on 2026-12-18 with the pinned fzf 0.76.0 (96b2a980, linux_amd64) in WSL under <c>script</c>, input
/// <c>alpha</c> and <c>beta</c>, Ctrl-C after a second:
/// <c>script -q -e -c "stty rows R cols C -onlcr; env -i TERM=xterm-256color FZF_DEFAULT_OPTS= ./fzf OPTIONS &lt; in.txt" /dev/null</c>.
/// Each literal is split before ESC[?2026h, where fzf starts a synchronized frame.
/// </summary>
internal static class FzfBorderCaptures
{
    /// <summary>20 columns by 6 rows: <c>--border=rounded --border-label=LBL</c>.</summary>
    public static ReadOnlySpan<byte> RoundedWithLabel =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[5A\u001b[G\u001b[K\r\u001b[;38;5;59m╭──────────────────╮\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r╰──────────────────╯\u001b[5A\u001b[9G\u001b[;38;5;145mLBL\u001b[1B\u001b[3G\u001b[3G\u001b[0m                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[3A\u001b[3G\u001b[3B\u001b[3G                 \u001b[3G\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[2A\u001b[3G\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236malpha\u001b[0m         \u001b[19G \u001b[19G\u001b[1A\u001b[3G\u001b[;38;5;236m▌\u001b[0m beta          \u001b[19G \u001b[19G\u001b[2B\u001b[3G  \u001b[;38;5;144m2/2\u001b[;38;5;59m ──────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8;

    /// <summary>30 columns by 12 rows: <c>--border --margin=1,2,3,4 --padding=1,2,0,3</c>.</summary>
    public static ReadOnlySpan<byte> MarginAndPadding =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[11A\u001b[G\u001b[K\u001b[1B\u001b[5G\u001b[;38;5;59m╭──────────────────────╮\u001b[1B\u001b[5G│ \u001b[27G │\u001b[1B\u001b[5G│ \u001b[27G │\u001b[1B\u001b[5G│ \u001b[27G │\u001b[1B\u001b[5G│ \u001b[27G │\u001b[1B\u001b[5G│ \u001b[27G │\u001b[1B\u001b[5G│ \u001b[27G │\u001b[1B\u001b[5G╰──────────────────────╯\u001b[5A\u001b[10G\u001b[10G\u001b[0m                \u001b[10G\u001b[1B\u001b[10G                \u001b[10G\u001b[1B\u001b[10G                \u001b[10G\u001b[1B\u001b[10G                \u001b[10G\u001b[1B\u001b[10G                \u001b[10G\u001b[4A\u001b[10G\u001b[4B\u001b[10G                \u001b[10G\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[1A\u001b[10G\u001b[0m  \u001b[;38;5;144m0/2\u001b[;38;5;59m ─────────\u001b[0m \u001b[1B\u001b[12G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[2A\u001b[10G\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236malpha\u001b[0m        \u001b[25G \u001b[25G\u001b[1A\u001b[10G\u001b[;38;5;236m▌\u001b[0m beta         \u001b[25G \u001b[25G\u001b[1A\u001b[10G                \u001b[10G\u001b[3B\u001b[10G  \u001b[;38;5;144m2/2\u001b[;38;5;59m ─────────\u001b[0m \u001b[1B\u001b[12G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[12G\u001b[?25h\u001b[?7h\u001b[?2026l"u8;

    /// <summary>20 columns by 6 rows: <c>--border --border-label=ABCDEFGHIJKLMNOPQRSTUVWXYZ --border-label-pos=5</c>.</summary>
    public static ReadOnlySpan<byte> WideLabelFromColumnFive =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[5A\u001b[G\u001b[K\r\u001b[;38;5;59m╭──────────────────╮\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r╰──────────────────╯\u001b[5A\u001b[-5G\u001b[;38;5;145mABCDEFGHIJKLMNOPQR··\u001b[1B\u001b[3G\u001b[3G\u001b[0m                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[3A\u001b[3G\u001b[3B\u001b[3G                 \u001b[3G\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[1A\u001b[3G\u001b[0m  \u001b[;38;5;144m0/2\u001b[;38;5;59m ──────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[2A\u001b[3G\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236malpha\u001b[0m         \u001b[19G \u001b[19G\u001b[1A\u001b[3G\u001b[;38;5;236m▌\u001b[0m beta          \u001b[19G \u001b[19G\u001b[2B\u001b[3G  \u001b[;38;5;144m2/2\u001b[;38;5;59m ──────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8;

    /// <summary>30 columns by 12 rows: <c>--border --margin=10%,15% --padding=25%</c>, which fzf shrinks to fit.</summary>
    public static ReadOnlySpan<byte> PercentMarginAndPadding =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[11A\u001b[G\u001b[K\u001b[5G\u001b[;38;5;59m╭────────────────────╮\u001b[1B\u001b[5G│ \u001b[25G │\u001b[1B\u001b[5G│ \u001b[25G │\u001b[1B\u001b[5G│ \u001b[25G │\u001b[1B\u001b[5G│ \u001b[25G │\u001b[1B\u001b[5G│ \u001b[25G │\u001b[1B\u001b[5G│ \u001b[25G │\u001b[1B\u001b[5G│ \u001b[25G │\u001b[1B\u001b[5G│ \u001b[25G │\u001b[1B\u001b[5G│ \u001b[25G │\u001b[1B\u001b[5G│ \u001b[25G │\u001b[1B\u001b[5G╰────────────────────╯\u001b[8A\u001b[14G\u001b[14G\u001b[0m     \u001b[14G\u001b[1B\u001b[14G     \u001b[14G\u001b[1B\u001b[14G     \u001b[14G\u001b[1B\u001b[14G     \u001b[14G\u001b[1B\u001b[14G     \u001b[14G\u001b[1B\u001b[14G     \u001b[14G\u001b[5A\u001b[14G\u001b[5B\u001b[14G     \u001b[14G\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[2A\u001b[14G\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236m··\u001b[18G\u001b[0m \u001b[18G\u001b[1A\u001b[14G\u001b[;38;5;236m▌\u001b[0m ··\u001b[18G \u001b[18G\u001b[1A\u001b[14G     \u001b[14G\u001b[1A\u001b[14G     \u001b[14G\u001b[4B\u001b[14G  \u001b[;38;5;144m..\u001b[1B\u001b[16G\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[16G\u001b[?25h\u001b[?7h\u001b[?2026l"u8;
}
