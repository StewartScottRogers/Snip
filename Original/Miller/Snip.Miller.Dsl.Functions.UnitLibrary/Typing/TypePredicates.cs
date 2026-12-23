namespace Snip.Miller.Dsl.Functions.TypingFunctions;

/// <summary>
/// Miller's <c>is_*</c> type predicates, ported from <c>pkg/bifs/types.go</c> and checked against mlr 6.24.0.
/// Each takes the argument's <c>typeof</c> name (so a function literal, whose value slot holds
/// <see cref="MillerValue.Absent"/>, is seen as <c>funct</c>) and the value itself.
/// </summary>
internal static class TypePredicates
{
    /// <summary>Gets every predicate by its Miller name, in Miller's order.</summary>
    public static IReadOnlyList<KeyValuePair<string, Func<string, MillerValue, bool>>> All { get; } =
    [
        new("is_absent", (type, _) => type == "absent"),
        new("is_array", (type, _) => type == "array"),
        new("is_bool", (type, _) => type == "bool"),
        new("is_boolean", (type, _) => type == "bool"),
        new("is_bytes", (type, _) => type == "bytes"),
        new("is_empty", (type, _) => type == "empty"),
        new("is_empty_map", (type, value) => type == "map" && value.MapValue.Count == 0),
        new("is_error", (type, _) => type == "error"),
        new("is_float", (type, _) => type == "float"),
        new("is_int", (type, _) => type == "int"),
        new("is_map", (type, _) => type == "map"),
        new("is_nan", (type, value) => type == "float" && double.IsNaN(value.FloatValue)),
        new("is_nonempty_map", (type, value) => type == "map" && value.MapValue.Count > 0),
        new("is_not_array", (type, _) => type != "array"),
        new("is_not_empty", (type, _) => type is not ("absent" or "empty")),
        new("is_not_map", (type, _) => type != "map"),
        new("is_not_null", (type, _) => type is not ("absent" or "empty" or "null")),
        new("is_null", (type, _) => type is "absent" or "empty" or "null"),
        new("is_numeric", (type, _) => type is "int" or "float"),
        new("is_present", (type, _) => type != "absent"),
        new("is_string", (type, _) => type is "string" or "empty"),
    ];

    /// <summary>Gives the <c>typeof</c> name of the call's only argument: <c>funct</c> for a function literal.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The type name.</returns>
    public static string TypeNameOfArgument(MillerFunctionCall call) =>
        call.TryGetCallback(0, out _) ? "funct" : call.Arguments[0].TypeName;
}
