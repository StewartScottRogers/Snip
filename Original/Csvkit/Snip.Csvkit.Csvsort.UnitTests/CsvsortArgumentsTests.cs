using System.Numerics;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvsort.UnitTests;

/// <summary>csvsort's parser and what <c>main</c> reads from it (csvsort.py lines 22-60, cli.py lines 352-389).</summary>
[TestClass]
public sealed class CsvsortArgumentsTests
{
    private static CommonArguments Parse(params string[] arguments) =>
        new(CsvsortArguments.CreateParser(_ => null).Parse(arguments, new CsvkitToolEnvironment(_ => null, false, false, 0, File.OpenRead).ParserConsole).Values!);

    [TestMethod]
    [DataRow(new string[0], 1024, DisplayName = "-y defaults to 1024")]
    [DataRow(new[] { "-y", "0" }, 0, DisplayName = "-y 0")]
    [DataRow(new[] { "--snifflimit", "-2" }, -2, DisplayName = "--snifflimit -2 is kept")]
    public void SniffLimit_Given_IsTheLimit(string[] arguments, int expected)
    {
        BigInteger? limit = CsvsortArguments.SniffLimit(Parse(arguments));

        Assert.AreEqual(new BigInteger(expected), limit);
    }

    [TestMethod]
    public void SniffLimit_MinusOne_IsNone()
    {
        BigInteger? limit = CsvsortArguments.SniffLimit(Parse("-y", "-1"));

        Assert.IsNull(limit);
    }

    [TestMethod]
    public void TypeArguments_EveryTypeOption_IsRead()
    {
        Agate.Types.Inference.CsvkitTypeArguments arguments = CsvsortArguments.TypeArguments(Parse("--blanks", "--null-value", "x", "y", "-I", "--no-leading-zeroes", "--date-format", "%d", "--datetime-format", "%H"));

        Assert.IsTrue(arguments.Blanks);
        CollectionAssert.AreEqual(new[] { "x", "y" }, arguments.NullValues!.ToArray());
        Assert.IsTrue(arguments.NoInference);
        Assert.AreEqual("en_US", arguments.Locale);
        Assert.IsTrue(arguments.NoLeadingZeroes);
        Assert.AreEqual("%d", arguments.DateFormat);
        Assert.AreEqual("%H", arguments.DatetimeFormat);
    }

    [TestMethod]
    public void TypeArguments_Defaults_InferEveryType()
    {
        Agate.Types.Inference.CsvkitTypeArguments arguments = CsvsortArguments.TypeArguments(Parse());

        Assert.AreEqual(new Agate.Types.Inference.CsvkitTypeArguments(NullValues: arguments.NullValues), arguments);
        Assert.IsEmpty(arguments.NullValues!);
    }
}
