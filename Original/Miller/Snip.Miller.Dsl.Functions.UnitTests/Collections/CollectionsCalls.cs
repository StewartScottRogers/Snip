namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>Calls a Miller function through the full registry, with arguments written as JSON text.</summary>
internal static class CollectionsCalls
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    private static readonly MillerFunctionContext Context = new(TimeProvider.System, new FakeTimeZoneLookup(), new FakeSystemRunner(), new FakeFileStatusReader());

    /// <summary>Calls <paramref name="name"/> with <paramref name="arguments"/>.</summary>
    public static MillerValue Call(string name, params MillerValue[] arguments)
    {
        MillerFunctionResolution resolution = Registry.Resolve(name, arguments.Length);
        Assert.AreEqual(MillerFunctionResolutionOutcome.Resolved, resolution.Outcome, resolution.Message);
        return resolution.Implementation!(new MillerFunctionCall(name, arguments, Context));
    }

    /// <summary>
    /// Calls <paramref name="name"/> with arguments separated by <c>|</c>, each JSON text, <c>absent</c> or
    /// <c>error</c>, and shows the result as <see cref="Show"/> does.
    /// </summary>
    public static string Run(string name, string arguments) =>
        Show(Call(name, arguments.Length == 0 ? [] : [.. arguments.Split('|').Select(Argument)]));

    /// <summary>Reads one argument: <c>absent</c>, <c>error</c>, or JSON text.</summary>
    public static MillerValue Argument(string text) => text switch
    {
        "absent" => MillerValue.Absent,
        "error" => MillerValue.Error,
        _ => Json(text),
    };

    /// <summary>Decodes JSON text through <c>json_parse</c>.</summary>
    public static MillerValue Json(string text) => Call("json_parse", MillerValue.FromString(text));

    /// <summary>Shows a value: a collection as single-line JSON, absent as <c>(absent)</c>, any other as it prints.</summary>
    public static string Show(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Absent => "(absent)",
        MillerValueKind.Map or MillerValueKind.Array => Call("json_stringify", value).OutputText,
        _ => value.OutputText,
    };
}
