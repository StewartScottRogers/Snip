using System.Globalization;

namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>Calls a conversion function through the registry, with arguments and result written as text.</summary>
internal static class ConversionCalls
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    /// <summary>
    /// Calls <paramref name="name"/> with <c>|</c>-separated arguments: <c>absent</c>, <c>empty</c>,
    /// <c>error</c>, <c>true</c>, <c>false</c>, <c>map</c> (empty), <c>s:text</c> for a string literal,
    /// <c>d:text</c> for a value inferred from data, or a number (an int when it parses as one, otherwise a float).
    /// </summary>
    /// <param name="name">The function name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result as <see cref="Describe"/> writes it.</returns>
    public static string Evaluate(string name, string arguments) =>
        Call(name, [.. arguments.Split('|').Select(Parse)]);

    /// <summary>Calls <paramref name="name"/> with <paramref name="arguments"/>.</summary>
    /// <param name="name">The function name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result as <see cref="Describe"/> writes it.</returns>
    public static string Call(string name, params MillerValue[] arguments) => CallWritingTo(TextWriter.Null, name, arguments);

    /// <summary>Calls <paramref name="name"/> with <paramref name="arguments"/> and a standard output.</summary>
    /// <param name="standardOutput">The program's standard output.</param>
    /// <param name="name">The function name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result as <see cref="Describe"/> writes it.</returns>
    public static string CallWritingTo(TextWriter standardOutput, string name, params MillerValue[] arguments)
    {
        MillerFunctionContext context = MillerFunctionContextTests.CreateContext();
        context.StandardOutput = standardOutput;
        MillerFunctionResolution resolution = Registry.Resolve(name, arguments.Length);
        return Describe(resolution.Implementation!(new MillerFunctionCall(name, arguments, context)));
    }

    /// <summary>Writes a value as Miller's <c>typeof</c>, a space, and the text <c>print</c> shows.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The description.</returns>
    public static string Describe(MillerValue value) =>
        $"{value.TypeName} {(value.Kind == MillerValueKind.Absent ? string.Empty : MillerValueText.Format(value))}";

    /// <summary>Makes a map value from name and value pairs.</summary>
    /// <param name="entries">The names and values.</param>
    /// <returns>The map value.</returns>
    public static MillerValue Map(params (string Name, MillerValue Value)[] entries)
    {
        MillerMap map = new();
        foreach ((string name, MillerValue value) in entries)
        {
            map.Put(name, value);
        }

        return MillerValue.FromMap(map);
    }

    /// <summary>Makes an array value.</summary>
    /// <param name="elements">The elements.</param>
    /// <returns>The array value.</returns>
    public static MillerValue Array(params MillerValue[] elements) => MillerValue.FromArray(elements);

    /// <summary>Makes a string value.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The string value.</returns>
    public static MillerValue S(string text) => MillerValue.FromString(text);

    /// <summary>Makes a value inferred from data.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The value.</returns>
    public static MillerValue D(string text) => MillerValue.InferFromText(text);

    private static MillerValue Parse(string token) => token switch
    {
        "absent" => MillerValue.Absent,
        "empty" => MillerValue.Empty,
        "error" => MillerValue.Error,
        "true" => MillerValue.True,
        "false" => MillerValue.False,
        "map" => MillerValue.FromMap(new MillerMap()),
        _ when token.StartsWith("s:", StringComparison.Ordinal) => MillerValue.FromString(token[2..]),
        _ when token.StartsWith("d:", StringComparison.Ordinal) => MillerValue.InferFromText(token[2..]),
        _ when long.TryParse(token, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long whole) => MillerValue.FromInt(whole),
        _ => MillerValue.FromFloat(double.Parse(token, CultureInfo.InvariantCulture)),
    };
}
