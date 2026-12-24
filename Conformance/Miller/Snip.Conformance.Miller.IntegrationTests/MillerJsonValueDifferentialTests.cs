using System.Text;
using System.Text.Json;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares which values <c>snip data</c> quotes in JSON with the pinned mlr 6.24.0, and reads the output back with a
/// strict JSON parser: hex such as 7879 without quotes is a number, and 6a6b is no JSON at all.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerJsonValueDifferentialTests
{
    // Bytes whose hex is all digits, bytes whose hex has a letter, and no bytes: in a field, a map, an array, an array in an array and a map in an array.
    private const string Bytes =
        "{\"f\":bytes(\"xy\"),\"g\":bytes(\"jk\"),\"e\":bytes(\"\"),\"m\":{\"x\":bytes(\"xy\"),\"y\":{\"z\":bytes(\"jk\")}}," +
        "\"a\":[bytes(\"xy\"),bytes(\"\"),[bytes(\"jk\")],{\"q\":bytes(\"xy\")}],\"s\":[bytes(\"xy\"),bytes(\"jk\")]}";

    private const string NumberTexts =
        "0xff\n-0xFF\n0b11\n0o17\n1_000\n1.\n.5\n+5\n-.5\n5.E3\n1E+5\nInf\n+Inf\n-Inf\nNaN\n-nan\n007\n08\n1e\n0x\n1.2.3\n-0\n+0\n-0.0\n0x1.8p1\n" +
        "9223372036854775808\n0xffffffffffffffff\n1e999\ntrue\nnull\n-\n.\n 1\n1 \n--5\n+0xff\n0B11\n1d\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--ojson")]
    [DataRow("--ojson", "--jvstack")]
    [DataRow("--ojson", "--no-jvstack")]
    [DataRow("--ojson", "--jvquoteall")]
    [DataRow("--ojson", "--jlistwrap")]
    [DataRow("--ojson", "--no-jlistwrap")]
    [DataRow("--ojson", "--no-auto-unflatten")]
    [DataRow("--ojsonl")]
    [DataRow("--ojsonl", "--jvstack")]
    [DataRow("--ojsonl", "--no-jvstack")]
    [DataRow("--ojsonl", "--jvquoteall")]
    [DataRow("--ojsonl", "--jlistwrap")]
    public async Task Run_BytesInJsonOutput_MatchMlrAndReadAsStrings(params string[] flags)
    {
        await this.AssertMatchesAsJsonAsync(string.Empty, ["-n", .. flags, "put", "end{emit1 " + Bytes + "}"]);
        await this.AssertMatchesAsJsonAsync(string.Empty, ["-n", .. flags, "put", "end{@b=bytes(\"xy\");@c=[bytes(\"jk\")];emit @*;emitp @c;emitf @b,@c}"]);
        await this.AssertMatchesAsJsonAsync("a=1\n", [.. flags, "put", "-q", "$*=" + Bytes + ";tee > stdout, $*"]);
    }

    [TestMethod]
    [DataRow("dump " + Bytes)]
    [DataRow("print " + Bytes)]
    [DataRow("@b=bytes(\"xy\");@c=[bytes(\"\"),bytes(\"jk\")];dump")]
    [DataRow("print json_stringify(" + Bytes + ")")]
    [DataRow("print json_stringify(" + Bytes + ",true)")]
    [DataRow("print json_stringify(bytes(\"jk\"));print json_stringify(bytes(\"\"));print json_stringify([bytes(\"xy\")])")]
    [DataRow("print json_parse(json_stringify(" + Bytes + "))")]
    public async Task Run_BytesInDslJsonText_MatchMlrAndReadAsStrings(string statements) =>
        await this.AssertMatchesAsJsonAsync(string.Empty, "-n", "put", "end{" + statements + "}");

    /// <summary>What <c>-C</c> colours, YAML and the formats that show a map as JSON text are not JSON as a whole, so only mlr's bytes are compared.</summary>
    [TestMethod]
    [DataRow("--ojson", "-C")]
    [DataRow("--ojsonl", "-C")]
    [DataRow("--oyaml")]
    [DataRow("--ocsv")]
    [DataRow("--oxtab", "--no-auto-flatten")]
    public async Task Run_BytesInOtherOutput_MatchMlr(params string[] flags) =>
        await this.AssertMatchesAsync(string.Empty, ["-n", .. flags, "put", "end{emit1 " + Bytes + ";dump " + Bytes + "}"]);

    [TestMethod]
    [DataRow("flatten", "then", "unflatten")]
    [DataRow("json-stringify")]
    [DataRow("json-stringify", "--jvstack")]
    [DataRow("sort", "-f", "f")]
    [DataRow("count-distinct", "-f", "m")]
    [DataRow("stats1", "-a", "mode", "-f", "f,g")]
    public async Task Run_BytesThroughAVerb_MatchMlrAndReadAsJson(params string[] verb) =>
        await this.AssertMatchesAsJsonAsync(string.Empty, ["-n", "--ojsonl", "put", "end{emit1 " + Bytes + "}", "then", .. verb]);

    [TestMethod]
    [DataRow]
    [DataRow("-S")]
    [DataRow("-A")]
    [DataRow("-O")]
    [DataRow("--jvquoteall")]
    public async Task Run_TextsThatLookLikeNumbers_MatchMlrAndReadAsJson(params string[] flags) =>
        await this.AssertMatchesAsJsonAsync(NumberTexts, ["--inidx", "--ifs", ";", "--ojsonl", .. flags, "put", "$2=$1 . \"\";$3={\"x\":[$1]};$4=json_stringify([$1])"]);

    [TestMethod]
    [DataRow("sec2gmt(0)")]
    [DataRow("sec2gmtdate(0)")]
    [DataRow("sec2dhms(500000)")]
    [DataRow("fsec2hms(5000.25)")]
    [DataRow("strptime(\"2023-01-01\",\"%Y-%m-%d\")")]
    [DataRow("0xff")]
    [DataRow("\"0xff\"")]
    [DataRow("hexfmt(-1)")]
    [DataRow("fmtnum(17,\"%x\")")]
    [DataRow("fmtnum(17,\"%d items\")")]
    [DataRow("1 . 2")]
    [DataRow("\"true\"")]
    [DataRow("1<2")]
    [DataRow("splitax(\"3,4\",\",\")")]
    [DataRow("json_parse(\"null\")")]
    public async Task Run_ValueOfAnotherKind_MatchesMlrAndReadsAsJson(string value) =>
        await this.AssertMatchesAsJsonAsync(string.Empty, "-n", "--ojsonl", "put", ProgramWriting(value));

    /// <summary>mlr itself writes these without quotes, as <c>+Inf</c>, <c>NaN</c> and <c>(error)</c>, which is not JSON.</summary>
    [TestMethod]
    [DataRow("1/0")]
    [DataRow("-1/0")]
    [DataRow("0/0")]
    [DataRow("\"a\" . bytes(\"xy\")")]
    public async Task Run_ValueMlrWritesAsNoJson_MatchesMlr(string value)
    {
        await this.AssertMatchesAsync(string.Empty, "-n", "--ojsonl", "put", ProgramWriting(value));
        await this.AssertMatchesAsJsonAsync(string.Empty, "-n", "--ojsonl", "--jvquoteall", "put", "end{emit1 {\"f\":" + value + "}}");
    }

    [TestMethod]
    [DataRow("--ojson")]
    [DataRow("--ojsonl")]
    public async Task Run_AbsentQuotingAll_MatchesMlr(string format) =>
        await this.AssertMatchesAsJsonAsync(string.Empty, "-n", format, "--jvquoteall", "put", "end{emit1 {\"f\":@n,\"a\":[@n,1,{\"b\":@n}]}}");

    private static string ProgramWriting(string value) =>
        $"end{{emit1 {{\"f\":{value},\"m\":{{\"x\":{value}}},\"a\":[{value},[{value}]]}};print json_stringify([{value}])}}";

    private async Task AssertMatchesAsJsonAsync(string standardInput, params string[] arguments)
    {
        byte[] output = await this.AssertMatchesAsync(standardInput, arguments);

        AssertReadsAsJsonValues(output);
    }

    private async Task<byte[]> AssertMatchesAsync(string standardInput, params string[] arguments)
    {
        ProcessResult result = await MillerComparer.AssertMatchesWithInputAsync(TestContext, standardInput, arguments);
        Assert.AreEqual(0, result.ExitCode);
        Assert.AreNotEqual(0, result.StandardOutput.Length);
        return result.StandardOutput.ToArray();
    }

    /// <summary>Reads one or more JSON values, which throws at the first text that is not JSON.</summary>
    private static void AssertReadsAsJsonValues(byte[] output)
    {
        int values = 0;
        try
        {
            Utf8JsonReader reader = new(output, new JsonReaderOptions { AllowMultipleValues = true });
            while (reader.Read())
            {
                values++;
            }
        }
        catch (JsonException exception)
        {
            Assert.Fail($"Not JSON: {exception.Message}\n{Encoding.UTF8.GetString(output)}");
        }

        Assert.AreNotEqual(0, values);
    }
}
