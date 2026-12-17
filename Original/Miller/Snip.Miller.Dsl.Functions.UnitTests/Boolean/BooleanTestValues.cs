namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>Reads the operands of the measured cases, and shows a result as <c>mlr ... print</c> shows it.</summary>
internal static class BooleanTestValues
{
    /// <summary>
    /// Reads <c>absent</c>, <c>error</c>, <c>true</c>, <c>false</c>, a double-quoted string literal, or
    /// number text, as the DSL gives that literal.
    /// </summary>
    public static MillerValue Read(string literal) => literal switch
    {
        "absent" => MillerValue.Absent,
        "error" => MillerValue.Error,
        "true" => MillerValue.True,
        "false" => MillerValue.False,
        _ when literal.StartsWith('"') => MillerValue.FromString(literal[1..^1]),
        _ => MillerValue.InferFromText(literal),
    };

    /// <summary>Shows a value as <c>print</c> does, with <c>absent</c> for absent so it is told apart from empty.</summary>
    public static string Show(MillerValue value) => value.Kind == MillerValueKind.Absent ? "absent" : value.OutputText;

    /// <summary>Makes a map from name and value pairs.</summary>
    public static MillerValue Map(params (string Name, MillerValue Value)[] entries)
    {
        MillerMap map = new();
        foreach ((string name, MillerValue value) in entries)
        {
            map.Put(name, value);
        }

        return MillerValue.FromMap(map);
    }

    /// <summary>Makes an array.</summary>
    public static MillerValue Array(params MillerValue[] elements) => MillerValue.FromArray(elements);

    /// <summary>Makes an int.</summary>
    public static MillerValue Int(long value) => MillerValue.FromInt(value);
}
