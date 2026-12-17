namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>Adds the implementations of Miller's Collections function class to a registry.</summary>
internal static class CollectionsFunctionRegistrar
{
    /// <summary>Adds this class's implementations to <paramref name="registry"/>: every Collections function.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.Register("append", new MillerFunction(ArrayFunctions.Append));
        registry.Register("arrayify", new MillerFunction(ArrayFunctions.Arrayify));
        registry.Register("concat", new MillerFunction(ArrayFunctions.Concat));
        registry.Register("depth", new MillerFunction(SizeFunctions.Depth));
        registry.Register("flatten", new MillerFunction(FlattenFunctions.Flatten));
        registry.Register("get_keys", new MillerFunction(ArrayFunctions.GetKeys));
        registry.Register("get_values", new MillerFunction(ArrayFunctions.GetValues));
        registry.Register("haskey", new MillerFunction(MembershipFunctions.HasKey));
        registry.Register("hasvalue", new MillerFunction(MembershipFunctions.HasValue));
        registry.Register("json_parse", new MillerFunction(JsonFunctions.JsonParse));
        registry.Register("json_stringify", new MillerFunction(JsonFunctions.JsonStringify));
        registry.Register("leafcount", new MillerFunction(SizeFunctions.Leafcount));
        registry.Register("length", new MillerFunction(SizeFunctions.Length));
        registry.Register("mapdiff", new MillerFunction(MapFunctions.MapDiff));
        registry.Register("mapexcept", new MillerFunction(MapFunctions.MapExcept));
        registry.Register("mapselect", new MillerFunction(MapFunctions.MapSelect));
        registry.Register("mapsum", new MillerFunction(MapFunctions.MapSum));
        registry.Register("unflatten", new MillerFunction(FlattenFunctions.Unflatten));
    }
}
