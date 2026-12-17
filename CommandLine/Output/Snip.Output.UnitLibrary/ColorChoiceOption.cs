namespace Snip.Output;

/// <summary>Reads the value of a <c>--color</c> option: <c>auto</c>, <c>always</c> or <c>never</c>, exactly as written.</summary>
public static class ColorChoiceOption
{
    /// <summary>The values <c>--color</c> accepts, in the order help lists them.</summary>
    public static IReadOnlyList<string> AcceptedValues { get; } = ["auto", "always", "never"];

    /// <summary>Reads one <c>--color</c> value.</summary>
    /// <param name="value">The option's value as given on the command line.</param>
    /// <param name="choice">The choice it names, or <see cref="ColorChoice.Auto"/> when it names none.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> is <c>auto</c>, <c>always</c> or <c>never</c>.</returns>
    public static bool TryParse(string value, out ColorChoice choice)
    {
        ArgumentNullException.ThrowIfNull(value);
        choice = value switch
        {
            "always" => ColorChoice.Always,
            "never" => ColorChoice.Never,
            _ => ColorChoice.Auto,
        };
        return value is "auto" or "always" or "never";
    }
}
