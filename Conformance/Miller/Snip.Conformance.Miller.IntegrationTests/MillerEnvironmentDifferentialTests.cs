using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares with the pinned mlr 6.24.0 what a program's <c>ENV</c> assignments and <c>--tz</c> do within the run: the programs it
/// starts get them, and are found with them (ADR-0282).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerEnvironmentDifferentialTests
{
    // The command prints the variable through cmd or through sh, whichever the platform's shell is.
    private const string Show = "echo [%SNIP_X%] [$SNIP_X]";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("print system(\"" + Show + "\")")]
    [DataRow("print | \"" + Show + "\", 1")]
    [DataRow("print exec(\"cmd\", [\"/c\", \"" + Show + "\"]).exec(\"sh\", [\"-c\", \"" + Show + "\"])")]
    public async Task Run_ProgramAssignsAVariable_ItsCommandsSeeItAsMlrs(string statement)
    {
        ProcessResult result = await MillerComparer.AssertMatchesAsync(this.TestContext, "-n", "put", $"end{{ENV[\"SNIP_X\"] = \"seen\"; {statement}}}");

        if (!statement.Contains("exec", StringComparison.Ordinal))
        {
            Assert.Contains("[seen]", Encoding.UTF8.GetString(result.StandardOutput.Span));
        }
    }

    [TestMethod]
    [DataRow("end{ENV[\"SNIP_X\"] = \"a\"; unset ENV[\"SNIP_X\"]; print \"[\".ENV[\"SNIP_X\"].\"]\"; print system(\"" + Show + "\")}")]
    [DataRow("end{print system(\"echo %TZ% $TZ\")}")]
    [DataRow("end{print 1; ENV[\"a=b\"] = \"c\"; print 2}")]
    [DataRow("end{print 1; ENV[\"SNIP_X\"] = \"a\\u0000b\"; print 2}")]
    [DataRow("end{unset ENV[\"a=b\"]; print 1}")]
    [DataRow("end{ENV[\"PATH\"] = \"nowhere\"; print exec(\"hostname\"); print exec(\"cmd\", [\"/c\", \"echo x\"]); print exec(\"sh\", [\"-c\", \"echo x\"])}")]
    [DataRow("end{print exec(\"cmd\", [\"/c\", \"echo x\"]); print exec(\"sh\", [\"-c\", \"echo $0\"]); print exec(\"nosuchprogram\")}")]
    [DataRow("end{ENV[\"COMSPEC\"] = \"nosuchprogram\"; print system(\"echo x\")}")]
    public async Task Run_ProgramChangesTheEnvironment_AnswersAsMlr(string program) =>
        await MillerComparer.AssertMatchesAsync(this.TestContext, "-n", "--tz", "UTC", "put", program);
}
