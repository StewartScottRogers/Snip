using Snip.Fzf.Options;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>The markers fzf 0.76.0 draws beside a selected result of several lines (<c>--marker-multi-line</c>).</summary>
/// <param name="Top">Beside its first line.</param>
/// <param name="Middle">Beside the lines between.</param>
/// <param name="Bottom">Beside its last line.</param>
public sealed record FzfMultiLineMarkers(string Top, string Middle, string Bottom)
{
    /// <summary>fzf's markers on a Unicode terminal.</summary>
    public static FzfMultiLineMarkers Unicode { get; } = new("╻", "┃", "╹");

    /// <summary>fzf's markers under <c>--no-unicode</c>.</summary>
    public static FzfMultiLineMarkers Ascii { get; } = new(".", "|", "'");

    private static FzfMultiLineMarkers None { get; } = new(string.Empty, string.Empty, string.Empty);

    /// <summary>
    /// The marker and the multi-line markers after fzf's <c>postProcessOptions</c>: an empty one empties the other's
    /// default, and the narrower is padded with spaces to the wider.
    /// </summary>
    /// <param name="marker">The <c>--marker</c> given, or <see langword="null"/>.</param>
    /// <param name="multiLineMarker">The <c>--marker-multi-line</c> given, of 0, 3 or 6 columns, or <see langword="null"/>.</param>
    /// <param name="defaultMarker">The marker when none is given.</param>
    /// <param name="defaultMarkers">The multi-line markers when none are given and the marker is not empty.</param>
    /// <returns>The marker and the multi-line markers, equally wide.</returns>
    internal static (string Marker, FzfMultiLineMarkers Markers) Resolve(string? marker, string? multiLineMarker, string defaultMarker, FzfMultiLineMarkers defaultMarkers)
    {
        string single = FirstLine(marker) ?? (FirstLine(multiLineMarker)?.Length == 0 ? string.Empty : defaultMarker);
        FzfMultiLineMarkers markers = FirstLine(multiLineMarker) is string given ? Parse(given) : DefaultBeside(single, defaultMarkers);
        int width = Math.Max(FzfDisplayWidth.Of(single), FzfDisplayWidth.Of(markers.Top));
        return (Padded(single, width), new FzfMultiLineMarkers(Padded(markers.Top, width), Padded(markers.Middle, width), Padded(markers.Bottom, width)));
    }

    private static string? FirstLine(string? sign) => sign?.Split('\n', 2)[0];

    private static FzfMultiLineMarkers DefaultBeside(string marker, FzfMultiLineMarkers defaultMarkers) => marker.Length == 0 ? None : defaultMarkers;

    /// <summary><c>parseMarkerMultiLine</c>: the text cut into three parts, each of a third of its columns or the character that passes it.</summary>
    private static FzfMultiLineMarkers Parse(string text)
    {
        int third = FzfDisplayWidth.Of(text) / 3;
        string[] parts = [string.Empty, string.Empty, string.Empty];
        int part = 0;
        int left = third;
        foreach (string grapheme in FzfDisplayWidth.Graphemes(text))
        {
            left -= FzfDisplayWidth.OfGrapheme(grapheme);
            parts[part] += grapheme;
            if (left <= 0)
            {
                part++;
                left = third;
            }

            if (part == parts.Length)
            {
                break;
            }
        }

        return new FzfMultiLineMarkers(parts[0], parts[1], parts[2]);
    }

    private static string Padded(string marker, int width) => marker + new string(' ', Math.Max(0, width - FzfDisplayWidth.Of(marker)));
}
