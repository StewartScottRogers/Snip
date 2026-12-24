using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>-x</c> and <c>MLR_FAIL_ON_DATA_ERROR</c> with the pinned mlr 6.24.0. No program here writes to standard error after the
/// failing record: mlr's verbs run beside its writer, so whether that text comes out differs from run to run.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerDataErrorDifferentialTests
{
    private const string AtSecond = "NR==2{$c=abs(\"x\")}";

    private static readonly string[] Operands =
        ["3", "1.5", "\"x\"", "\"\"", "true", "[1,2]", "{\"a\":[1,{}]}", "abs(\"e\")", "@n", "bytes(\"ab\")", "-7", "\"a\\\"b\\tc\""];

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("$c=system(\"x\")")]
    [DataRow("$c=exec(\"x\",[\"y\"])")]
    [DataRow("NR==2{$c=system(\"x\");$d=exec(\"x\");$e=system(3);$f=abs(\"x\")}")]
    public async Task Run_CommandsDisabled_StopsAsMlr(string program) =>
        await this.AssertStopsAsync("--icsv", "--ojson", "--no-shell", "-x", "put", program, "in.csv");

    /// <summary>One field for each operand, or for each pair of them, so one run compares every reason of a function.</summary>
    [TestMethod]
    [DataRow("abs(@1);floor(@1);sgn(@1);exp(@1);cbrt(@1);bitcount(@1);-(@1);~(@1);!(@1)")]
    [DataRow("int(@1);float(@1);boolean(@1);bytes(@1);min(@1);max(@1);urandelement(@1)")]
    [DataRow("(@1)+(@2);(@1)-(@2);(@1)*(@2);(@1)/(@2)")]
    [DataRow("(@1)//(@2);(@1)%(@2);(@1)**(@2);(@1).+(@2)")]
    [DataRow("(@1)&(@2);(@1)^(@2);(@1)<<(@2);(@1)>>(@2);(@1)>>>(@2)")]
    [DataRow("(@1)==(@2);(@1)<(@2);(@1)<=>(@2);(@1)=~(@2);(@1)!=~(@2)")]
    [DataRow("(@1)&&(@2);(@1)||(@2);(@1)^^(@2);(@1).(@2)")]
    [DataRow("atan2(@1,@2);roundm(@1,@2);int(@1,@2)")]
    [DataRow("madd(@1,@2,5);mexp(2,@1,@2);logifit(@1,@2,3)")]
    [DataRow("(@1)[@2];[1,2][@1:2];[1,2][1:@1];(@1)[[@2]];(@1)?1:2;$[[@1]];ENV[@1]")]
    public async Task Run_EveryOperand_GivesMlrsReasons(string expressions) =>
        await this.AssertStopsAsync("--icsv", "--ojson", "-x", "put", ProgramOf(expressions.Split(';')), "in.csv");

    [TestMethod]
    [DataRow("$*=mapsum($*,{\"q\":abs(\"x\")})")]
    [DataRow("emit mapsum($*,{\"q\":abs(\"x\")})")]
    [DataRow("e=abs(\"x\");NR==2{$c=e}")]
    [DataRow("$c=abs(abs(\"x\"))")]
    [DataRow("@q=abs(\"x\");end{emit @q}")]
    [DataRow("print NR;NR==2{$c=abs(\"x\")}")]
    [DataRow("func f(x) {$z=[1];$z[0]=3;return 1} $c=f(2)")]
    public async Task Run_ErrorReachesAField_StopsAsMlr(string program) => await this.AssertStopsAsync("--icsv", "--ojson", "-x", "put", program, "in.csv");

    [TestMethod]
    [DataRow("@c=abs(\"x\")")]
    [DataRow("$c={\"d\":abs(\"x\")}")]
    [DataRow("print abs(\"x\")")]
    [DataRow("$c=abs(\"x\");unset $c")]
    [DataRow("$c=abs(\"\");$d=abs($nosuch);$e=\"(error)\"")]
    public async Task Run_NoFieldHoldsAnError_RunsAsMlr(string program) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(this.TestContext, "--icsv", "--ojson", "-x", "put", program, "in.csv")).ExitCode);

    [TestMethod]
    [DataRow("--ocsv")]
    [DataRow("--ojsonl")]
    [DataRow("--onidx")]
    [DataRow("--oxtab")]
    [DataRow("--opprint")]
    [DataRow("--omd")]
    [DataRow("--oyaml")]
    public async Task Run_OutputFormat_WritesWhatMlrWritesBefore(string format) => await this.AssertStopsAsync("--icsv", format, "-x", "put", AtSecond, "in.csv");

    [TestMethod]
    [DataRow("--icsv", "--ojson", "-x", "put", AtSecond, "then", "tac", "in.csv")]
    [DataRow("--icsv", "--ojson", "-x", "put", "NR==3{$c=abs(\"x\")}", "in.csv", "in.csv")]
    [DataRow("-n", "-x", "put", "end{emit {\"c\":abs(\"x\")}}")]
    [DataRow("--icsv", "--ocsv", "-x", "put", "$c={\"d\":abs(\"x\")}", "in.csv")]
    public async Task Run_PlaceOfTheRecord_IsNamedAsMlr(params string[] arguments) => await this.AssertStopsAsync(arguments);

    /// <summary>mlr reads 500 records at a time, and writes a batch once it went through every verb.</summary>
    [TestMethod]
    [DataRow(499)]
    [DataRow(500)]
    [DataRow(501)]
    [DataRow(1200)]
    public async Task Run_LongInput_StopsWhereMlrStops(int record)
    {
        string input = string.Concat(Enumerable.Range(1, 1200).Select(number => $"a={number}\n"));

        ProcessResult result = await MillerComparer.AssertMatchesWithInputAsync(this.TestContext, input, "--ojson", "-x", "put", $"NR=={record}{{$c=abs(\"x\")}}");

        Assert.AreEqual(1, result.ExitCode);
    }

    [TestMethod]
    [DataRow("1", 1)]
    [DataRow("0", null)]
    [DataRow("", 0)]
    public async Task Run_Variable_CountsAsMlr(string value, int? exitCode)
    {
        Dictionary<string, string?> variables = new() { ["MLR_FAIL_ON_DATA_ERROR"] = value };

        ProcessResult result = await MillerComparer.AssertMatchesInEnvironmentAsync(this.TestContext, variables, "--icsv", "--ojson", "put", AtSecond, "in.csv");

        Assert.AreEqual(exitCode ?? result.ExitCode, result.ExitCode);
    }

    /// <summary>Text from the data, with a quote, a line end, a control character and characters of several bytes, stands in the reason as it is.</summary>
    [TestMethod]
    public async Task Run_AnyText_IsNamedAsMlr()
    {
        string input = "{\"a\":\"x\\\"y\\nz\\u0001\\\\ h\u00E9\u2192\"}\n{\"a\":\"" + new string('w', 100_000) + "\"}\n";
        foreach (int record in new[] { 1, 2 })
        {
            ProcessResult result = await MillerComparer.AssertMatchesWithInputAsync(this.TestContext, input, "--json", "-x", "put", $"NR=={record}{{$c=abs($a)}}");
            Assert.AreEqual(1, result.ExitCode);
        }
    }

    private static string ProgramOf(string[] expressions)
    {
        StringBuilder program = new();
        int number = 0;
        foreach (string expression in expressions)
        {
            foreach (string first in Operands)
            {
                foreach (string second in expression.Contains("@2", StringComparison.Ordinal) ? Operands : [string.Empty])
                {
                    program.Append(FormattableString.Invariant($"$f{++number}={expression.Replace("@1", first, StringComparison.Ordinal).Replace("@2", second, StringComparison.Ordinal)};\n"));
                }
            }
        }

        return program.ToString();
    }

    private async Task AssertStopsAsync(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(this.TestContext, arguments)).ExitCode);
}
