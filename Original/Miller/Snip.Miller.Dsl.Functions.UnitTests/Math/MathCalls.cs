using System.Globalization;

namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>Calls a math function through the registry, with arguments and result written as text.</summary>
internal static class MathCalls
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    /// <summary>
    /// Calls <paramref name="name"/> with space-separated arguments (none for an empty string): <c>absent</c>,
    /// <c>empty</c>, <c>error</c>, <c>true</c>, <c>false_</c>, <c>map</c> (empty), <c>array</c> (<c>[1]</c>),
    /// <c>emptyarray</c>, <c>s:text</c> for a string, or a number (an int when it parses as one, otherwise a float).
    /// </summary>
    /// <param name="name">The function name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <param name="randomSource">The random source, or <see langword="null"/> for the context's own.</param>
    /// <returns>The result as Miller's <c>typeof</c>, a space, and the text <c>print</c> shows.</returns>
    public static string Evaluate(string name, string arguments, IMillerRandomSource? randomSource = null)
    {
        MillerValue[] values = arguments.Length == 0 ? [] : [.. arguments.Split(' ').Select(Parse)];
        return Format(Call(name, values, randomSource));
    }

    /// <summary>Calls <paramref name="name"/> as <see cref="Evaluate"/> does, in a run that keeps the reasons of errors.</summary>
    /// <param name="name">The function name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The reason, or the result as <see cref="Evaluate"/> writes it when it is not an error with a reason.</returns>
    public static string Reason(string name, string arguments)
    {
        using MillerErrorReasons reasons = MillerErrorReasons.StartRun();
        reasons.AreKept = true;
        MillerValue result = Call(name, arguments.Length == 0 ? [] : [.. arguments.Split(' ').Select(Parse)]);
        return result.ErrorReason ?? Format(result);
    }

    /// <summary>Calls <paramref name="name"/> with <paramref name="values"/>.</summary>
    /// <param name="name">The function name.</param>
    /// <param name="values">The arguments.</param>
    /// <param name="randomSource">The random source, or <see langword="null"/> for the context's own.</param>
    /// <returns>The value the call gives.</returns>
    public static MillerValue Call(string name, MillerValue[] values, IMillerRandomSource? randomSource = null)
    {
        MillerFunctionContext context = MillerFunctionContextTests.CreateContext();
        if (randomSource is not null)
        {
            context.RandomSource = randomSource;
        }

        MillerFunctionResolution resolution = Registry.Resolve(name, values.Length);
        return resolution.Implementation!(new MillerFunctionCall(name, values, context));
    }

    /// <summary>Writes a value as Miller's <c>typeof</c>, a space, and the text <c>print</c> shows.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    public static string Format(MillerValue value) => $"{value.TypeName} {value.OutputText}";

    private static MillerValue Parse(string token) => token switch
    {
        "absent" => MillerValue.Absent,
        "empty" => MillerValue.Empty,
        "error" => MillerValue.Error,
        "true" => MillerValue.True,
        "false_" => MillerValue.False,
        "map" => MillerValue.FromMap(new MillerMap()),
        "array" => MillerValue.FromArray([MillerValue.FromInt(1)]),
        "emptyarray" => MillerValue.FromArray([]),
        _ when token.StartsWith("s:", StringComparison.Ordinal) => MillerValue.FromString(token[2..]),
        _ when long.TryParse(token, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long whole) => MillerValue.FromInt(whole),
        _ => MillerValue.FromFloat(double.Parse(token, CultureInfo.InvariantCulture)),
    };
}
