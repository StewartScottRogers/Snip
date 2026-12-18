using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.In2csv.UnitTests;

/// <summary>Runs in2csv over in-memory files and standard input, and captures its exit code and both outputs.</summary>
internal static class In2csvRunner
{
    internal static readonly Dictionary<string, string> Files = new(StringComparer.Ordinal)
    {
        ["data.csv"] = "a,b,c,d\n1,true,2020-01-02,x\n2.50,no,2021-12-31,\n",
        ["semicolon.csv"] = "a;b\n3;2\n",
        ["single.csv"] = "a\n1\n2\n",
        ["comment.csv"] = "# note\na,b\n3,2\n",
        ["long.csv"] = "a,b\n1,2,3\n",
        ["blankheader.csv"] = "a,,a\n3,2,3\n",
        ["names.fixed"] = "Alice 30\nBob   4 \n",
        ["noextension"] = "Alice 30\n",
        ["schema.csv"] = "column,start,length\nname,1,5\nage,6,3\n",
        ["zero.csv"] = "column,start,length\nname,0,5\nage,5,3\n",
        ["data.json"] = "[{\"a\": 1, \"b\": {\"c\": true}, \"d\": [1.5, \"x\"]}, {\"a\": 2.0, \"e\": null}]",
        ["keyed.js"] = "{\"rows\": [{\"x\": \"hello\"}], \"other\": 1}",
        ["data.ndjson"] = "{\"a\": 1}\n{\"a\": 2, \"b\": \"z\"}\n",
        ["places.geojson"] = "{\"type\": \"FeatureCollection\", \"features\": [{\"type\": \"Feature\", \"id\": 1, \"properties\": {\"name\": \"A\", \"meta\": {\"k\": 1}}, \"geometry\": {\"type\": \"Point\", \"coordinates\": [1.5, 2, 3]}}, {\"type\": \"Feature\", \"properties\": {\"tags\": [\"x\", 2]}, \"geometry\": null}]}",
        ["sheet.xlsx"] = "PK",
        ["data.txt"] = "a\n",
    };

    internal static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "")
    {
        CsvkitToolEnvironment environment = new(_ => null, false, false, 0, path => Files.TryGetValue(path, out string? text) ? new MemoryStream(Encoding.UTF8.GetBytes(text)) : throw new FileNotFoundException(path));
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = In2csvTool.Run(arguments, new StringReader(standardInput), output, error, environment, new FixedTimeProvider());
        return (exitCode, output.ToString(), error.ToString());
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
    }
}
