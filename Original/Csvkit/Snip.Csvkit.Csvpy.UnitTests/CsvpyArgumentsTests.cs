using System.Numerics;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvpy.UnitTests;

/// <summary>csvpy's parser and what <c>main</c> reads from it (csvpy.py lines 11-61, cli.py lines 352-389).</summary>
[TestClass]
public sealed class CsvpyArgumentsTests
{
    private static CommonArguments Parse(params string[] arguments) =>
        new(CsvpyArguments.CreateParser(_ => null).Parse(arguments, new CsvkitToolEnvironment(_ => null, false, false, 0, File.OpenRead).ParserConsole).Values!);

    [TestMethod]
    public void CreateParser_OwnOptions_SetTheirDestinations()
    {
        CommonArguments values = Parse("--dict", "--agate", "--no-number-ellipsis", "-I", "data.csv");

        Assert.IsTrue(CommonArguments.IsTrue(values.GetAttribute("as_dict")));
        Assert.IsTrue(CommonArguments.IsTrue(values.GetAttribute("as_agate")));
        Assert.IsTrue(CommonArguments.IsTrue(values.GetAttribute("no_number_ellipsis")));
        Assert.IsTrue(CommonArguments.IsTrue(values.GetAttribute("no_inference")));
        Assert.AreEqual("data.csv", values.GetAttribute("input_path"));
    }

    [TestMethod]
    public void CreateParser_Defaults_AreOff()
    {
        CommonArguments values = Parse();

        Assert.IsFalse(CommonArguments.IsTrue(values.GetAttribute("as_dict")));
        Assert.IsFalse(CommonArguments.IsTrue(values.GetAttribute("as_agate")));
        Assert.IsFalse(CommonArguments.IsTrue(values.GetAttribute("no_number_ellipsis")));
        Assert.IsFalse(values.Values.Contains("line_numbers"));
        Assert.IsFalse(values.Values.Contains("zero_based"));
        Assert.IsFalse(values.Values.Contains("add_bom"));
    }

    [TestMethod]
    [DataRow(new string[0], 1024, DisplayName = "-y defaults to 1024")]
    [DataRow(new[] { "-y", "0" }, 0, DisplayName = "-y 0")]
    [DataRow(new[] { "--snifflimit", "-2" }, -2, DisplayName = "--snifflimit -2 is kept")]
    public void SniffLimit_Given_IsTheLimit(string[] arguments, int expected)
    {
        BigInteger? limit = CsvpyArguments.SniffLimit(Parse(arguments));

        Assert.AreEqual(new BigInteger(expected), limit);
    }

    [TestMethod]
    public void SniffLimit_MinusOne_IsNone()
    {
        BigInteger? limit = CsvpyArguments.SniffLimit(Parse("-y", "-1"));

        Assert.IsNull(limit);
    }

    [TestMethod]
    public void TypeArguments_EveryTypeOption_IsRead()
    {
        CsvkitTypeArguments arguments = CsvpyArguments.TypeArguments(Parse("--blanks", "--null-value", "x", "y", "-I", "--no-leading-zeroes", "--date-format", "%d", "--datetime-format", "%H"));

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
        CsvkitTypeArguments arguments = CsvpyArguments.TypeArguments(Parse());

        Assert.AreEqual(new CsvkitTypeArguments(NullValues: arguments.NullValues), arguments);
        Assert.IsEmpty(arguments.NullValues!);
    }

    [TestMethod]
    public void SniffLimitAndTypeArguments_Null_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvpyArguments.SniffLimit(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvpyArguments.TypeArguments(null!));
    }
}
