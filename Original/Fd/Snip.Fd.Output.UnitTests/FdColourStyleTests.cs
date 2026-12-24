namespace Snip.Fd.Output;

/// <summary>Pins how fd 10.5.2 rendered LS_COLORS styles, measured on 2026-12-16 and 2026-12-23.</summary>
[TestClass]
public sealed class FdColourStyleTests
{
    [TestMethod]
    [DataRow("01;34", "1;34")]
    [DataRow("0;38;5;81", "38;5;81")]
    [DataRow("4;38;5;203", "4;38;5;203")]
    [DataRow("1;2;3;4;5;7;8;9", "1;2;3;4;5;7;8;9")]
    [DataRow("91;44", "44;38;5;9")]
    [DataRow("100;97", "48;5;8;38;5;15")]
    [DataRow("00;48;5;9", "48;5;9")]
    [DataRow("38;2;1;2;3", "38;2;1;2;3")]
    [DataRow("6;39;49;22", "5")]
    [DataRow("5;7", "5;7")]
    [DataRow("31;39;32", "32")]
    [DataRow("41;49;42", "42")]
    [DataRow("1;31;0;4", "4;31")]
    [DataRow("31;0", "31")]
    [DataRow("1;38;5", "1")]
    [DataRow("1;48;2;1;2", "1")]
    [DataRow("38;7;1;31", "")]
    [DataRow("+31", "31")]
    [DataRow("001;0031", "1;31")]
    [DataRow("4;24;58;5;3;35", "35")]
    [DataRow("58;2;1;2;3;1", "1")]
    [DataRow("1;2;22;3;23;5;25;7;27;8;28;9;29;34", "34")]
    [DataRow("21;26;50;255;1", "1")]
    public void Parse_MeasuredStyle_RendersFdParameters(string codes, string expected)
    {
        Assert.AreEqual(expected, FdColourStyle.Parse(codes));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("0")]
    [DataRow("31;zz")]
    [DataRow("0;\n38;5;185")]
    [DataRow("38;5;300")]
    [DataRow("00")]
    [DataRow("++1")]
    [DataRow("+")]
    [DataRow("-1")]
    [DataRow(" 31")]
    [DataRow("31;")]
    [DataRow("\u001b[31m")]
    public void Parse_NoOrInvalidStyle_ReturnsNull(string codes)
    {
        Assert.IsNull(FdColourStyle.Parse(codes));
    }

    [TestMethod]
    [DataRow("38;5")]
    [DataRow("38")]
    [DataRow("48;7;1")]
    [DataRow("31;39")]
    [DataRow("0;0")]
    public void Parse_StyleThatSetsNothing_IsEmpty(string codes)
    {
        Assert.AreEqual(string.Empty, FdColourStyle.Parse(codes));
    }

    [TestMethod]
    public void Parse_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FdColourStyle.Parse(null!));
    }
}
