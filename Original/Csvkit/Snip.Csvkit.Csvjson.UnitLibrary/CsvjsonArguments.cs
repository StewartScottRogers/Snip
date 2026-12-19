using System.Numerics;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvjson;

/// <summary>
/// csvjson's parser (csvkit 2.2.0's <c>csvkit/utilities/csvjson.py</c> lines 15-55): every common option (its
/// <c>override_flags</c> is empty), then <c>-i</c>, <c>-k</c>, <c>--lat</c>, <c>--lon</c>, <c>--type</c>,
/// <c>--geometry</c>, <c>--crs</c>, <c>--no-bbox</c>, <c>--stream</c>, <c>-y</c> and <c>-I</c>; and the
/// <c>argparser.error</c> checks its <c>main</c> makes (lines 61-74).
/// </summary>
public static class CsvjsonArguments
{
    /// <summary>The tool's <c>description</c> (line 13).</summary>
    public const string Description = "Convert a CSV file into JSON (or GeoJSON).";

    /// <summary>The <c>argparser.error</c> message when no file is given and standard input is a terminal (line 91).</summary>
    public const string NoInputError = "You must provide an input file or piped data.";

    /// <summary>Creates csvjson's parser, as <c>CSVKitUtility.__init__</c> and <c>add_arguments</c> build it.</summary>
    /// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/>; read for <c>PYTHONIOENCODING</c>.</param>
    /// <returns>The parser.</returns>
    public static ArgumentParser CreateParser(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentParser parser = CommonOptions.CreateParser("csvjson", Description, string.Empty, [], readEnvironmentVariable);
        parser.AddArgument(new Argument { OptionStrings = ["-i", "--indent"], Dest = "indent", Type = ArgumentType.Int, Help = "Indent the output JSON this many spaces. Disabled by default." });
        parser.AddArgument(new Argument { OptionStrings = ["-k", "--key"], Dest = "key", Help = "Output JSON as an object keyed by a given column, KEY, rather than as an array. All column values must be unique. If --lat and --lon are specified, this column is used as the GeoJSON Feature ID." });
        parser.AddArgument(new Argument { OptionStrings = ["--lat"], Dest = "lat", Help = "A column index or name containing a latitude. Output will be GeoJSON instead of JSON. Requires --lon." });
        parser.AddArgument(new Argument { OptionStrings = ["--lon"], Dest = "lon", Help = "A column index or name containing a longitude. Output will be GeoJSON instead of JSON. Requires --lat." });
        parser.AddArgument(new Argument { OptionStrings = ["--type"], Dest = "type", Help = "A column index or name containing a GeoJSON type. Output will be GeoJSON instead of JSON. Requires --lat and --lon." });
        parser.AddArgument(new Argument { OptionStrings = ["--geometry"], Dest = "geometry", Help = "A column index or name containing a GeoJSON geometry. Output will be GeoJSON instead of JSON. Requires --lat and --lon." });
        parser.AddArgument(new Argument { OptionStrings = ["--crs"], Dest = "crs", Help = "A coordinate reference system string to be included with GeoJSON output. Requires --lat and --lon." });
        parser.AddArgument(new Argument { OptionStrings = ["--no-bbox"], Dest = "no_bbox", Action = ArgumentAction.StoreTrue, Help = "Disable the calculation of a bounding box." });
        parser.AddArgument(new Argument { OptionStrings = ["--stream"], Dest = "streamOutput", Action = ArgumentAction.StoreTrue, Help = "Output JSON as a stream of newline-separated objects, rather than an as an array." });
        parser.AddArgument(new Argument { OptionStrings = ["-y", "--snifflimit"], Dest = "sniff_limit", Type = ArgumentType.Int, Default = new BigInteger(1024), Help = "Limit CSV dialect sniffing to the specified number of bytes. Specify \"0\" to disable sniffing entirely, or \"-1\" to sniff the entire file." });
        parser.AddArgument(new Argument { OptionStrings = ["-I", "--no-inference"], Dest = "no_inference", Action = ArgumentAction.StoreTrue, Help = "Disable type inference (and --locale, --date-format, --datetime-format, --no-leading-zeroes) when parsing the input." });
        return parser;
    }

    /// <summary>The first of <c>main</c>'s <c>argparser.error</c> checks the options fail (lines 61-74), in source order.</summary>
    /// <param name="values">The parsed values.</param>
    /// <returns>The message, or <see langword="null"/> when the options pass.</returns>
    public static string? FindArgumentError(CommonArguments values)
    {
        ArgumentNullException.ThrowIfNull(values);
        bool lat = IsGiven(values, "lat");
        bool lon = IsGiven(values, "lon");
        (bool Fails, string Message)[] checks =
        [
            (lat && !lon, "--lon is required whenever --lat is specified."),
            (lon && !lat, "--lat is required whenever --lon is specified."),
            (OnlyWithLat(values, "crs", lat), "--crs is only allowed when --lat and --lon are also specified."),
            (OnlyWithLat(values, "type", lat), "--type is only allowed when --lat and --lon are also specified."),
            (OnlyWithLat(values, "geometry", lat), "--geometry is only allowed when --lat and --lon are also specified."),
            (StreamKeyWithoutGeo(values, lat && lon), "--key is only allowed with --stream when --lat and --lon are also specified."),
        ];
        return checks.FirstOrDefault(check => check.Fails).Message;
    }

    private static bool OnlyWithLat(CommonArguments values, string name, bool lat) => IsGiven(values, name) && !lat;

    private static bool StreamKeyWithoutGeo(CommonArguments values, bool geo) =>
        IsGiven(values, "key") && IsGiven(values, "streamOutput") && !geo;


    /// <summary>Python's truth value of <c>self.args.&lt;name&gt;</c>.</summary>
    /// <param name="values">The parsed values.</param>
    /// <param name="name">The destination.</param>
    /// <returns>Whether the option holds a true value.</returns>
    public static bool IsGiven(CommonArguments values, string name)
    {
        ArgumentNullException.ThrowIfNull(values);
        return CommonArguments.IsTrue(values.GetAttribute(name));
    }
}
