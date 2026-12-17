using System.Text;
using Snip.Ripgrep.Printer.Json;

namespace Snip.Ripgrep.Printer.UnitTests.Json;

/// <summary>Pins <see cref="JsonMessageBuilder"/>'s escaping to serde_json's, which rg's <c>--json</c> uses.</summary>
[TestClass]
public sealed class JsonMessageBuilderTests
{
    [TestMethod]
    public void Data_ControlCharacters_EscapesThemAsSerdeJsonDoes()
    {
        byte[] line = new JsonMessageBuilder().Data([0x08, 0x0c, 0x0d, 0x01, 0x1f, 0x7f, (byte)'/']).ToLine();

        Assert.AreEqual("{\"text\":\"\\b\\f\\r\\u0001\\u001f\u007f/\"}\n", Encoding.UTF8.GetString(line));
    }

    [TestMethod]
    public void Data_NonAsciiUtf8_WritesItRaw()
    {
        byte[] line = new JsonMessageBuilder().Data(Encoding.UTF8.GetBytes("café 😀")).ToLine();

        Assert.AreEqual("{\"text\":\"café 😀\"}\n", Encoding.UTF8.GetString(line));
    }

    [TestMethod]
    public void Data_InvalidUtf8_WritesBase64Bytes()
    {
        byte[] line = new JsonMessageBuilder().Data([0xc3]).ToLine();

        Assert.AreEqual("{\"bytes\":\"ww==\"}\n", Encoding.UTF8.GetString(line));
    }
}
