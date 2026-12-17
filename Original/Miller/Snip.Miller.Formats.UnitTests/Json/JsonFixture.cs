namespace Snip.Miller.Formats.Json;

/// <summary>The JSON input the JSON reader and writer tests share: one object with every kind of value, then a list of two objects.</summary>
internal static class JsonFixture
{
    /// <summary>Gets the input text.</summary>
    public static string Input { get; } =
        "{\"a\":1,\"b\":\"x\",\"c\":\"3\",\"d\":1.50,\"f\":true,\"g\":null,\"h\":[1,{\"x\":2},[]],\"i\":{},\"j\":{\"k\":{\"l\":\"m\"}},\"s\":\"q\\\"b\\\\s\\/\\t\\n\\u00e9\\u0001\\ud83d\\ude00\",\"n\":-0.0e5,\"e\":\"\"}\n[{\"z\":[1,2,\"x\",false]},{}]";
}
