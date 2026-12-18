using Snip.Jq.Evaluator.Catalogue;

namespace Snip.Jq.Builtins.Math.UnitTests;

/// <summary>
/// <see cref="JqMathBuiltins"/>: what each platform's jq-1.8.2 build registers.
/// </summary>
[TestClass]
public sealed class JqMathBuiltinsTests
{
    [TestMethod]
    public void Register_NullCatalogue_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqMathBuiltins.Register(null!, JqMathPlatform.Linux));
    }

    [TestMethod]
    [DataRow("sin", 0)]
    [DataRow("pow", 2)]
    [DataRow("fma", 3)]
    [DataRow("frexp", 0)]
    [DataRow("abs", 0)]
    [DataRow("have_literal_numbers", 0)]
    [DataRow("gamma", 0)]
    [DataRow("scalbln", 2)]
    public void Register_RunningPlatform_AddsTheBuiltin(string name, int arity)
    {
        JqBuiltinCatalogue catalogue = new();

        JqMathBuiltins.Register(catalogue);

        Assert.IsTrue(catalogue.TryFind(name, arity, out _));
    }

    [TestMethod]
    [DataRow(true, false, JqMathPlatform.Windows)]
    [DataRow(true, true, JqMathPlatform.Windows)]
    [DataRow(false, true, JqMathPlatform.MacOS)]
    [DataRow(false, false, JqMathPlatform.Linux)]
    public void CurrentPlatform_OperatingSystem_IsItsBuild(bool isWindows, bool isMacOS, JqMathPlatform expected)
    {
        JqMathPlatform actual = JqMathBuiltins.CurrentPlatform(isWindows, isMacOS);

        Assert.AreEqual(expected, actual);
    }
}
