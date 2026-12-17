using System.Globalization;

namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>Calls an arithmetic function through the registry, with arguments and result written as text.</summary>
internal static class ArithmeticCalls
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    /// <summary>
    /// Calls <paramref name="name"/> with space-separated arguments: <c>absent</c>, <c>empty</c>,
    /// <c>error</c>, <c>true</c>, <c>map</c>, <c>array</c>, <c>s:text</c> for a string, or a number
    /// (an int when it parses as one, otherwise a float).
    /// </summary>
    /// <param name="name">The function name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result as Miller's <c>typeof</c>, a space, and the text <c>print</c> shows.</returns>
    public static string Evaluate(string name, string arguments)
    {
        MillerValue[] values = [.. arguments.Split(' ').Select(Parse)];
        MillerFunctionResolution resolution = Registry.Resolve(name, values.Length);
        MillerValue result = resolution.Implementation!(new MillerFunctionCall(name, values, MillerFunctionContextTests.CreateContext()));
        return $"{result.TypeName} {result.OutputText}";
    }

    private static MillerValue Parse(string token) => token switch
    {
        "absent" => MillerValue.Absent,
        "empty" => MillerValue.Empty,
        "error" => MillerValue.Error,
        "true" => MillerValue.True,
        "map" => MillerValue.FromMap(new MillerMap()),
        "array" => MillerValue.FromArray([MillerValue.FromInt(1)]),
        _ when token.StartsWith("s:", StringComparison.Ordinal) => MillerValue.FromString(token[2..]),
        _ when long.TryParse(token, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long whole) => MillerValue.FromInt(whole),
        _ => MillerValue.FromFloat(double.Parse(token, CultureInfo.InvariantCulture)),
    };
}
