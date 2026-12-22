namespace Snip.Miller.Dsl.Parser;

[TestClass]
public sealed class DslProgramValidatorTests
{
    public static IEnumerable<object[]> ErrorCases => MeasuredCases.Read("ValidationErrorCases.txt");

    // What mlr prints for some of these comes after its checks: from building or running the program.
    public static IEnumerable<object[]> PassCases => ProgramsOf("ValidationPassCases.txt");

    public static IEnumerable<object[]> TreeCasesMlrAccepts
    {
        get
        {
            HashSet<object> rejected = [.. ErrorCases.Select(row => row[0])];
            return ProgramsOf("TreeCases.txt").Where(row => !rejected.Contains(row[0]));
        }
    }

    [TestMethod]
    [DynamicData(nameof(ErrorCases))]
    public void Validate_PutProgramMlrRejects_ThrowsMlrsMessage(string program, string expectedErrorLine)
    {
        DslValidationException exception = Assert.ThrowsExactly<DslValidationException>(
            () => DslProgramValidator.Validate(DslParser.Parse(program), DslProgramKind.Put));

        Assert.AreEqual(expectedErrorLine + "\n", exception.Message, program);
    }

    [TestMethod]
    [DynamicData(nameof(PassCases))]
    [DynamicData(nameof(TreeCasesMlrAccepts))]
    public void Validate_PutProgramPastMlrsChecks_Passes(string program)
    {
        DslProgramValidator.Validate(DslParser.Parse(program), DslProgramKind.Put);
    }

    [TestMethod]
    [DataRow("", "mlr: filter statement must not be empty\n")]
    [DataRow("# c", "mlr: filter statement must not be empty\n")]
    [DataRow(";;", "mlr: filter statement must not be empty\n")]
    [DataRow("filter true", "mlr: filter expressions must not also contain the \"filter\" keyword\n")]
    [DataRow("true; filter false", "mlr: filter expressions must not also contain the \"filter\" keyword\n")]
    [DataRow("if (true) { filter false }", "mlr: filter expressions must not also contain the \"filter\" keyword\n")]
    [DataRow("func f() { filter true }", "mlr: filter expressions must not also contain the \"filter\" keyword\n")]
    [DataRow("begin { filter $x }", "mlr: filter expressions must not also contain the \"filter\" keyword\n")]
    [DataRow("begin { filter true; $x = 1 }", "mlr: filter expressions must not also contain the \"filter\" keyword\n")]
    [DataRow("begin { $x = 1; filter true }", "mlr: begin/end blocks cannot refer to records via $x, $*, etc\n")]
    [DataRow("filter true; break", "mlr: filter expressions must not also contain the \"filter\" keyword\n")]
    [DataRow("break; filter true", "mlr: break statements are only valid within for/do/while loops\n")]
    [DataRow("1 = 2", "mlr: int_literal is not valid on the left-hand side of an assignment\n")]
    public void Validate_FilterProgramMlrRejects_ThrowsMlrsMessage(string program, string expectedMessage)
    {
        DslValidationException exception = Assert.ThrowsExactly<DslValidationException>(
            () => DslProgramValidator.Validate(DslParser.Parse(program), DslProgramKind.Filter));

        Assert.AreEqual(expectedMessage, exception.Message, program);
    }

    [TestMethod]
    [DataRow("begin {}")]
    [DataRow("$x = 1")]
    public void Validate_FilterProgramPastMlrsChecks_Passes(string program)
    {
        DslProgramValidator.Validate(DslParser.Parse(program), DslProgramKind.Filter);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(";")]
    public void Validate_EmptyPutProgram_Passes(string program)
    {
        DslProgramValidator.Validate(DslParser.Parse(program), DslProgramKind.Put);
    }

    [TestMethod]
    public void Validate_NullRoot_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => DslProgramValidator.Validate(null!, DslProgramKind.Put));
    }

    private static IEnumerable<object[]> ProgramsOf(string resourceName) =>
        MeasuredCases.Read(resourceName).Select(row => new[] { row[0] });
}
