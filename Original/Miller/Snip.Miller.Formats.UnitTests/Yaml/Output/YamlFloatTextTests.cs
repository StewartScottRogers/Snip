namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>Each text was measured with mlr 6.24.0: <c>mlr --ijson --oyaml cat</c>, and <c>put</c> for the infinities and NaN.</summary>
[TestClass]
public sealed class YamlFloatTextTests
{
    [TestMethod]
    [DataRow(0.0, "0")]
    [DataRow(-0.0, "-0")]
    [DataRow(1.0, "1")]
    [DataRow(20.5, "20.5")]
    [DataRow(1e5, "100000")]
    [DataRow(999999.5, "999999.5")]
    [DataRow(1e6, "1e+06")]
    [DataRow(123456789.25, "1.2345678925e+08")]
    [DataRow(0.0001, "0.0001")]
    [DataRow(0.00012345, "0.00012345")]
    [DataRow(1e-5, "1e-05")]
    [DataRow(-1.5e-10, "-1.5e-10")]
    [DataRow(5e-324, "5e-324")]
    [DataRow(double.MaxValue, "1.7976931348623157e+308")]
    [DataRow(double.PositiveInfinity, ".inf")]
    [DataRow(double.NegativeInfinity, "-.inf")]
    [DataRow(double.NaN, ".nan")]
    public void Of_Float_IsGosShorterNotation(double value, string expected) => Assert.AreEqual(expected, YamlFloatText.Of(value));
}
