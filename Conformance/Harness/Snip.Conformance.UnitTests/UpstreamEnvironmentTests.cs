namespace Snip.Conformance;

[TestClass]
public sealed class UpstreamEnvironmentTests
{
    [TestMethod]
    [DataRow("fd", "SNIP_UPSTREAM_FD")]
    [DataRow("Miller", "SNIP_UPSTREAM_MILLER")]
    public void VariableName_Upstream_MatchesSetDifferentialEnvironment(string upstream, string expected)
    {
        Assert.AreEqual(expected, UpstreamEnvironment.VariableName(upstream));
    }

    [TestMethod]
    [DataRow("/tools/fd", "/tools/fd")]
    [DataRow("", null)]
    [DataRow(null, null)]
    public void Find_VariableValue_IsThePathOrNullWhenUnset(string? value, string? expected)
    {
        Assert.AreEqual(expected, UpstreamEnvironment.Find("fd", name => name == "SNIP_UPSTREAM_FD" ? value : "wrong variable"));
    }
}
