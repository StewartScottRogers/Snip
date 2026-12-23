using System.Text;

namespace Snip.Gdu.Scanner.Archives;

[TestClass]
public sealed class TarNumberTests
{
    [TestMethod]
    [DataRow("0000644\0", 420L)]
    [DataRow("  17 \0 ", 15L)]
    [DataRow("\0\0\0\0", 0L)]
    [DataRow("7\0junk", 7L)]
    [DataRow("8", null)]
    [DataRow("-7", null)]
    public void Parse_Octal_ReadsDigitsUpToANul(string field, long? expected)
    {
        long? number = TarNumber.Parse(Encoding.ASCII.GetBytes(field));

        Assert.AreEqual(expected, number);
    }

    [TestMethod]
    [DataRow("800000000000000000000200", 512L)]
    [DataRow("ffffffffffffffffffffffff", -1L)]
    [DataRow("fffffffffffffffffffffe00", -512L)]
    [DataRow("800000007fffffffffffffff", long.MaxValue)]
    [DataRow("800000008000000000000000", null)]
    [DataRow("80ffffffffffffffffffffff", null)]
    public void Parse_Binary_ReadsTwosComplementOf64Bits(string field, long? expected)
    {
        long? number = TarNumber.Parse(Convert.FromHexString(field));

        Assert.AreEqual(expected, number);
    }
}
