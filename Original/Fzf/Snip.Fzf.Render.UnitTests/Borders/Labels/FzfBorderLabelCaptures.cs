namespace Snip.Fzf.Render.Borders.Labels;

/// <summary>
/// The bytes fzf 0.76.0 wrote to its terminal with a label holding colour codes or tabs, recorded unchanged up to where
/// it leaves the alternate screen. Measured on 2026-12-22 with the pinned fzf 0.76.0 (96b2a980, linux_amd64) in a Linux
/// container under <c>script</c>, 20 columns by 6 rows, as <see cref="FzfBorderCaptures"/> says. Each literal is split
/// before ESC[?2026h, where fzf starts a synchronized frame.
/// </summary>
internal static class FzfBorderLabelCaptures
{
    /// <summary><c>--border --border-label=$'\e[31mRED\e[0m\tX'</c>.</summary>
    public static ReadOnlySpan<byte> ColourAndTab =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[5A\u001b[G\u001b[K\r\u001b[;38;5;59m╭──────────────────╮\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r╰──────────────────╯\u001b[5A\u001b[6G\u001b[;38;5;145m\u001b[;31mRED\u001b[;38;5;145m     X\u001b[1B\u001b[3G\u001b[3G\u001b[0m                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[3A\u001b[3G\u001b[3B\u001b[3G                 \u001b[3G\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[1A\u001b[3G\u001b[0m  \u001b[;38;5;144m0/2\u001b[;38;5;59m ──────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[2A\u001b[3G\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236malpha\u001b[0m         \u001b[19G \u001b[19G\u001b[1A\u001b[3G\u001b[;38;5;236m▌\u001b[0m beta          \u001b[19G \u001b[19G\u001b[2B\u001b[3G  \u001b[;38;5;144m2/2\u001b[;38;5;59m ──────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8;

    /// <summary><c>--border --border-label=$'\e[1;32mABCDEFGHIJ\e[0;44mKLMNOPQRSTUVWXYZ\e[0m'</c>.</summary>
    public static ReadOnlySpan<byte> ColouredWiderThanBorder =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[5A\u001b[G\u001b[K\r\u001b[;38;5;59m╭──────────────────╮\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r╰──────────────────╯\u001b[5A\r\u001b[;38;5;145m\u001b[;1;32mABCDEFGHIJ\u001b[;38;5;145m\u001b[;38;5;145;44mKLMNOPQRST\u001b[1B\u001b[3G\u001b[3G\u001b[0m                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[3A\u001b[3G\u001b[3B\u001b[3G                 \u001b[3G\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[1A\u001b[3G\u001b[0m  \u001b[;38;5;144m0/2\u001b[;38;5;59m ──────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[2A\u001b[3G\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236malpha\u001b[0m         \u001b[19G \u001b[19G\u001b[1A\u001b[3G\u001b[;38;5;236m▌\u001b[0m beta          \u001b[19G \u001b[19G\u001b[2B\u001b[3G  \u001b[;38;5;144m2/2\u001b[;38;5;59m ──────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8;

    /// <summary><c>--border --tabstop=4 --border-label=$'A\tBC\tD'</c>.</summary>
    public static ReadOnlySpan<byte> TabsAtTabstopFour =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[5A\u001b[G\u001b[K\r\u001b[;38;5;59m╭──────────────────╮\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r╰──────────────────╯\u001b[5A\u001b[6G\u001b[;38;5;145mA   BC  D\u001b[1B\u001b[3G\u001b[3G\u001b[0m                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[3A\u001b[3G\u001b[3B\u001b[3G                 \u001b[3G\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[2A\u001b[3G\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236malpha\u001b[0m         \u001b[19G \u001b[19G\u001b[1A\u001b[3G\u001b[;38;5;236m▌\u001b[0m beta          \u001b[19G \u001b[19G\u001b[2B\u001b[3G  \u001b[;38;5;144m2/2\u001b[;38;5;59m ──────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8;

    /// <summary><c>--border --border-label-pos=5 --border-label=$'\e[32mABCDEFGHIJKLMNOPQRSTUVWXYZ'</c>.</summary>
    public static ReadOnlySpan<byte> ColouredWiderThanBorderFromColumnFive =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[5A\u001b[G\u001b[K\r\u001b[;38;5;59m╭──────────────────╮\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r╰──────────────────╯\u001b[5A\u001b[-5G\u001b[;38;5;145m\u001b[;32mABCDEFGHIJKLMNOPQRST\u001b[1B\u001b[3G\u001b[3G\u001b[0m                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[3A\u001b[3G\u001b[3B\u001b[3G                 \u001b[3G\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[2A\u001b[3G\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236malpha\u001b[0m         \u001b[19G \u001b[19G\u001b[1A\u001b[3G\u001b[;38;5;236m▌\u001b[0m beta          \u001b[19G \u001b[19G\u001b[2B\u001b[3G  \u001b[;38;5;144m2/2\u001b[;38;5;59m ──────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8;

    /// <summary><c>--border --no-color --border-label=$'\e[1;31mRED\e[0m\tX'</c>.</summary>
    public static ReadOnlySpan<byte> ColourAndTabWithoutColor =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[5A\u001b[G\u001b[K\r\u001b[;2m╭──────────────────╮\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r╰──────────────────╯\u001b[5A\u001b[6G\u001b[0m\u001b[;1mRED\u001b[0m     X\u001b[1B\u001b[3G\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[3A\u001b[3G\u001b[3B\u001b[3G                 \u001b[3G\u001b[;1m>\u001b[0m \u001b[;1m\u001b[2A\u001b[3G▌\u001b[0m \u001b[;1;7malpha\u001b[0m         \u001b[19G \u001b[19G\u001b[1A\u001b[3G\u001b[;2m▌\u001b[0m beta          \u001b[19G \u001b[19G\u001b[2B\u001b[3G  2/2\u001b[;2m ──────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8;

    /// <summary><c>--border --border-label=$'\e[0mABCDEFGHIJKLMNOPQRSTUVWXYZ'</c>.</summary>
    public static ReadOnlySpan<byte> ResetOnlyWiderThanBorder =>
        "\u001b[?1049h"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[5A\u001b[G\u001b[K\r\u001b[;38;5;59m╭──────────────────╮\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r│ \u001b[19G │\u001b[1B\r╰──────────────────╯\u001b[5A\r\u001b[;38;5;145mABCDEFGHIJKLMNOPQR··\u001b[1B\u001b[3G\u001b[3G\u001b[0m                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[1B\u001b[3G                 \u001b[3G\u001b[3A\u001b[3G\u001b[3B\u001b[3G                 \u001b[3G\u001b[;1;38;5;110m>\u001b[;38;5;110m \u001b[;1m\u001b[1A\u001b[3G\u001b[0m  \u001b[;38;5;144m0/2\u001b[;38;5;59m ──────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[2A\u001b[3G\u001b[;1;38;5;161;48;5;236m▌\u001b[;48;5;236m \u001b[;1;38;5;254;48;5;236malpha\u001b[0m         \u001b[19G \u001b[19G\u001b[1A\u001b[3G\u001b[;38;5;236m▌\u001b[0m beta          \u001b[19G \u001b[19G\u001b[2B\u001b[3G  \u001b[;38;5;144m2/2\u001b[;38;5;59m ──────────\u001b[0m \u001b[1B\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8 +
        "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[5G\u001b[?25h\u001b[?7h\u001b[?2026l"u8;
}
