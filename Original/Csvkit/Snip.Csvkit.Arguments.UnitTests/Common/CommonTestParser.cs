using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.UnitTests.Common;

/// <summary>A csvkit tool parser with only the common options, as <c>_init_common_parser</c> builds it, plus csvcut's <c>-c</c> and <c>-C</c>.</summary>
internal static class CommonTestParser
{
    internal static ArgumentParserConsole Console { get; } = new(_ => null, false, 0);

    internal static ArgumentParser Create(params string[] overrideFlags) =>
        CommonOptions.CreateParser("csvtool", "A tool.", string.Empty, overrideFlags, _ => null);

    internal static ArgumentParseOutcome ParseOutcome(string[] arguments, params string[] overrideFlags) =>
        Create(overrideFlags).Parse(arguments, Console);

    internal static CommonArguments Parse(params string[] arguments) =>
        new(ParseOutcome(arguments).Values!);

    internal static CommonArguments ParseWithColumns(params string[] arguments)
    {
        ArgumentParser parser = Create();
        parser.AddArgument(new Argument { OptionStrings = ["-c", "--columns"], Dest = "columns" });
        parser.AddArgument(new Argument { OptionStrings = ["-C", "--not-columns"], Dest = "not_columns" });
        return new CommonArguments(parser.Parse(arguments, Console).Values!);
    }

    internal static CommonArguments FromValues(Dictionary<string, object?> values) => new(new ArgumentValues(values));
}
