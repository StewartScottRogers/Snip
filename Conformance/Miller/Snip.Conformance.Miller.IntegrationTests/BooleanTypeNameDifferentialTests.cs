namespace Snip.Conformance.Miller;

/// <summary>Compares the name of the boolean type with the pinned mlr 6.24.0 wherever a program or a message shows it.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class BooleanTypeNameDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("end{print typeof(true); print typeof(1==2); print typeof(boolean(1)); print is_boolean(true)}")]
    public async Task TypeOf_Boolean_MatchesMlr(string program) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, "-n", "put", program)).ExitCode);

    [TestMethod]
    [DataRow("end{int x = true}")]
    [DataRow("end{print sort([1],true)}")]
    [DataRow("end{print any([1],true)}")]
    [DataRow("end{@x[true]=1}")]
    [DataRow("end{ENV[true]=\"x\"}")]
    public async Task Error_NamingABoolean_MatchesMlr(string program) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, "-n", "put", program)).ExitCode);

    [TestMethod]
    public async Task JsonInput_TopLevelBoolean_MatchesMlr() =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, "true\n", "--ijson", "--ojson", "cat")).ExitCode);
}
