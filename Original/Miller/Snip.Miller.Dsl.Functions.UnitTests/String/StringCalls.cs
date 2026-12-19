using System.Globalization;

namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// Calls string functions through the registry, with arguments and results written as short specs:
/// <c>s:abc</c> a string, <c>i:12</c> an int, <c>f:1.5</c> a float, <c>b:ab</c> the bytes of a UTF-8 text, <c>d:123</c> a value inferred from data
/// text, <c>true</c>, <c>absent</c>, <c>empty</c>, <c>error</c>, <c>map</c> and <c>arr</c> (empty), <c>map1</c>
/// (<c>{"a":1}</c>) and <c>arr1</c> (<c>[1]</c>). Results read as <c>type:text</c>, such as <c>string:abc</c>,
/// <c>int:3</c>, <c>absent</c> or <c>array:[int:3,float:4.5]</c>.
/// </summary>
internal static class StringCalls
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    /// <summary>Calls <paramref name="name"/> with the arguments <paramref name="specs"/> names, separated by <c>|</c>.</summary>
    public static MillerValue Call(string name, string specs)
    {
        MillerValue[] arguments = specs.Length == 0 ? [] : [.. specs.Split('|').Select(Parse)];
        return Call(name, arguments);
    }

    /// <summary>Calls <paramref name="name"/> with <paramref name="arguments"/>.</summary>
    public static MillerValue Call(string name, params MillerValue[] arguments)
    {
        MillerFunctionResolution resolution = Registry.Resolve(name, arguments.Length);
        Assert.IsNotNull(resolution.Implementation, resolution.Message);
        return resolution.Implementation(new MillerFunctionCall(name, arguments, MillerFunctionContextTests.CreateContext()));
    }

    /// <summary>Calls and describes the result.</summary>
    public static string CallAndDescribe(string name, string specs) => Describe(Call(name, specs));

    /// <summary>Makes a value from its spec.</summary>
    public static MillerValue Parse(string spec) => spec switch
    {
        "absent" => MillerValue.Absent,
        "empty" => MillerValue.Empty,
        "error" => MillerValue.Error,
        "true" => MillerValue.True,
        "map" => MillerValue.FromMap(new MillerMap()),
        "map1" => MillerValue.FromMap(OneEntryMap()),
        "arr" => MillerValue.FromArray([]),
        "arr1" => MillerValue.FromArray([MillerValue.FromInt(1)]),
        _ => ParseTagged(spec[..1], spec[2..]),
    };

    /// <summary>Describes a value as <c>type:text</c>.</summary>
    public static string Describe(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Absent or MillerValueKind.Empty or MillerValueKind.Error => value.TypeName,
        MillerValueKind.Array => "array:[" + string.Join(",", value.ArrayValue.Select(Describe)) + "]",
        MillerValueKind.Map => "map:{" + string.Join(",", value.MapValue.Select(entry => entry.Key + "=" + Describe(entry.Value))) + "}",
        _ => value.TypeName + ":" + value.OutputText,
    };

    private static MillerValue ParseTagged(string tag, string text) => tag switch
    {
        "s" => MillerValue.FromString(text),
        "i" => MillerValue.FromInt(long.Parse(text, CultureInfo.InvariantCulture)),
        "f" => MillerValue.FromFloat(double.Parse(text, CultureInfo.InvariantCulture)),
        "b" => MillerValue.FromBytes(System.Text.Encoding.UTF8.GetBytes(text)),
        _ => MillerValue.InferFromText(text),
    };

    private static MillerMap OneEntryMap()
    {
        MillerMap map = new();
        map.Put("a", MillerValue.FromInt(1));
        return map;
    }
}
