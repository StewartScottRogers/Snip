namespace Snip.Miller.Options;

/// <summary>Builds the three shapes most main flags take: a switch, a flag with a value, and a flag whose value is checked.</summary>
internal static class MillerFlagBuilder
{
    /// <summary>A flag that takes no argument.</summary>
    public static MillerFlag Switch(string name, Action<MillerOptions> apply, params string[] altNames)
        => new(name, altNames, input =>
        {
            apply(input.Options);
            return MillerFlagResult.Advance(input.Index + 1);
        });

    /// <summary>A flag that takes one argument, which it accepts as given.</summary>
    public static MillerFlag Valued(string name, Action<MillerOptions, string> apply, params string[] altNames)
        => Checked(name, (options, value) =>
        {
            apply(options, value);
            return null;
        }, altNames);

    /// <summary>A flag that takes one argument, which <paramref name="apply"/> may reject with an error message.</summary>
    public static MillerFlag Checked(string name, Func<MillerOptions, string, string?> apply, params string[] altNames)
        => new(name, altNames, input =>
        {
            if (!input.HasValue)
            {
                return MillerFlagResult.Error(MillerOptionMessages.MissingArgument(input.Flag));
            }

            string? error = apply(input.Options, input.Value);
            return error is null ? MillerFlagResult.Advance(input.Index + 2) : MillerFlagResult.Error(error);
        });

    /// <summary>A flag that skips <paramref name="width"/> arguments, itself included, without checking they are there.</summary>
    public static MillerFlag Skip(string name, int width, params string[] altNames)
        => new(name, altNames, input => MillerFlagResult.Advance(input.Index + width));

    /// <summary>A switch that sets the input format.</summary>
    public static MillerFlag Input(string name, string format, params string[] altNames)
        => Switch(name, o => o.Reader.InputFileFormat = format, altNames);

    /// <summary>A switch that sets the output format.</summary>
    public static MillerFlag Output(string name, string format, params string[] altNames)
        => Switch(name, o => o.Writer.OutputFileFormat = format, altNames);

    /// <summary>A switch that sets the input and output formats.</summary>
    public static MillerFlag Both(string name, string format, params string[] altNames)
        => Switch(name, o =>
        {
            o.Reader.InputFileFormat = format;
            o.Writer.OutputFileFormat = format;
        }, altNames);
}
