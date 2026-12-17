namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>Builds the stats tests' arguments as the DSL's literals would, and calls a function through the name table.</summary>
internal static class StatsCalls
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    /// <summary>Calls <paramref name="name"/> through the full registry with <paramref name="arguments"/>.</summary>
    public static MillerValue Call(string name, params MillerValue[] arguments) =>
        Registry.Resolve(name, arguments.Length).Implementation!(new MillerFunctionCall(name, arguments, MillerFunctionContextTests.CreateContext()));

    /// <summary>Calls <paramref name="name"/> and gives the text <c>print</c> writes for its answer.</summary>
    public static string Print(string name, params MillerValue[] arguments) => MillerElementText.Of(Call(name, arguments));

    /// <summary>A number literal (or empty for <c>""</c>), keeping its text as the DSL does.</summary>
    public static MillerValue Number(string text) => MillerValue.InferFromText(text);

    /// <summary>A string literal: never inferred as a number.</summary>
    public static MillerValue Text(string text) => text.Length == 0 ? MillerValue.Empty : MillerValue.FromString(text);

    /// <summary>An array literal of number literals.</summary>
    public static MillerValue Numbers(params string[] texts) => MillerValue.FromArray([.. texts.Select(Number)]);

    /// <summary>An array literal.</summary>
    public static MillerValue Array(params MillerValue[] elements) => MillerValue.FromArray(elements);

    /// <summary>A map literal.</summary>
    public static MillerValue Map(params (string Key, MillerValue Value)[] fields)
    {
        MillerMap map = new();
        foreach ((string key, MillerValue value) in fields)
        {
            map.Put(key, value);
        }

        return MillerValue.FromMap(map);
    }
}
