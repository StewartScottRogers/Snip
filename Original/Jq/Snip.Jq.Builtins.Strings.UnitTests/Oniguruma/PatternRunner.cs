namespace Snip.Jq.Builtins.Strings.UnitTests.Oniguruma;

/// <summary>
/// Runs every match of a pattern over a string as <c>[offset, length, string, capture names]</c>, the form the
/// pattern tests were measured in with the pinned jq-1.8.2; an error is <c>E:</c> and its message.
/// </summary>
internal static class PatternRunner
{
    private const string Program =
        "def t($s; $re): try ($s|[match($re;\"g\")]|map([.offset,.length,.string,(.captures|map(.name))])|tojson) catch (\"E:\" + .); t(.[0]; .[1])";

    public static string Matches(string text, string pattern)
    {
        string input = Snip.Jq.Json.Writing.JqValueDumper.Dump(
            new Snip.Jq.Json.Values.JqArray([new Snip.Jq.Json.Values.JqString(text), new Snip.Jq.Json.Values.JqString(pattern)]),
            new Snip.Jq.Json.Writing.JqDumpOptions { Pretty = false });
        string output = StringsProgramRunner.Run(Program, input);
        return output.StartsWith('"') ? ((Snip.Jq.Json.Values.JqString)Read(output)).Value : output;
    }

    private static Snip.Jq.Json.Values.JqValue Read(string json)
    {
        Snip.Jq.Json.Reading.JqInputReader reader = new(
            [System.Text.Encoding.UTF8.GetBytes(json)],
            new Snip.Jq.Json.Reading.JqInputOptions(false, false, Snip.Jq.Json.Reading.JqParserOptions.None));
        return reader.Next().Value!;
    }
}
