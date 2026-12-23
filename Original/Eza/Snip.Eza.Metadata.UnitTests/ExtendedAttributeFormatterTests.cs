namespace Snip.Eza.Metadata.UnitTests;

/// <summary>Pins the values <c>eza -l -@</c> 0.23.5 printed on Linux.</summary>
[TestClass]
public sealed class ExtendedAttributeFormatterTests
{
    [TestMethod]
    [DataRow("", "user.a: <empty>")]
    [DataRow("68656c6c6f", "user.a: \"hello\"")]
    [DataRow("616200", "user.a: \"ab\"")]
    [DataRow("610062", "user.a: \"a\\0b\"")]
    [DataRow("00", "user.a: \"\"")]
    [DataRow("c3a9", "user.a: \"é\"")]
    [DataRow("0001ff", "user.a: [00, 01, ff]")]
    [DataRow("ff000000000000000000000000000000", "user.a: [ff, 00, 00, 00, 00, 00, 00, 00, 00, 00, 00, 00, 00, 00, 00, 00]")]
    [DataRow("ff00000000000000000000000000000000", "user.a: <length 17>")]
    public void Format_Value_IsWrittenAsEzaDoes(string hexadecimal, string expected) =>
        Assert.AreEqual(expected, ExtendedAttributeFormatter.Format(new ExtendedAttribute("user.a", Convert.FromHexString(hexadecimal))));
}
