namespace Snip.Bat.Decorations.Style;

/// <summary>
/// Writes a file size the way bat's <c>Size:</c> header does: <c>4 B</c> below 1024 bytes, otherwise one
/// decimal in binary units (<c>1.5 KiB</c>, <c>1.2 MiB</c>), ties rounded to even as Rust's formatter does.
/// </summary>
public static class ByteSizeText
{
    private const string UnitPrefixes = "KMGTPE";

    /// <summary>
    /// Formats <paramref name="bytes"/> as bat 0.27.0's header does.
    /// </summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>The size text, such as <c>1023 B</c> or <c>1.0 KiB</c>.</returns>
    public static string Format(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        int exponent = (int)(Math.Log(bytes) / Math.Log(1024));
        double scaled = bytes / Math.Pow(1024, exponent);
        double rounded = Math.Round(scaled * 10, MidpointRounding.ToEven) / 10;
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{rounded:0.0} {UnitPrefixes[exponent - 1]}iB");
    }
}
