using Snip.Miller.Options;

namespace Snip.Miller;

/// <summary>
/// What the colour flags among a verb's own arguments ask for (<c>put -C</c>, <c>tee --key-color red</c>). mlr 6.24.0 has one setting for the
/// whole program, so they count for every verb and for the records that end the chain; the last flag wins, the main flags before the verbs' (measured).
/// </summary>
/// <param name="Colorization"><c>-C</c> or <c>-M</c>, the last one given; the default when there was none.</param>
/// <param name="KeyColor">The value of <c>--key-color</c>, or <see langword="null"/>.</param>
/// <param name="ValueColor">The value of <c>--value-color</c>, or <see langword="null"/>.</param>
internal readonly record struct MillerVerbColours(MillerColorization Colorization, string? KeyColor, string? ValueColor)
{
    /// <summary>Reads them from options that hold only a verb's own main flags.</summary>
    /// <param name="verbOptions">The options.</param>
    /// <returns>The colours.</returns>
    public static MillerVerbColours Of(MillerOptions verbOptions) => new(verbOptions.Colorization, verbOptions.KeyColor, verbOptions.ValueColor);

    /// <summary>Puts what was given over a run's main options.</summary>
    /// <param name="options">The main options.</param>
    public void ApplyTo(MillerOptions options)
    {
        options.Colorization = this.Colorization == MillerColorization.Default ? options.Colorization : this.Colorization;
        options.KeyColor = this.KeyColor ?? options.KeyColor;
        options.ValueColor = this.ValueColor ?? options.ValueColor;
    }
}
