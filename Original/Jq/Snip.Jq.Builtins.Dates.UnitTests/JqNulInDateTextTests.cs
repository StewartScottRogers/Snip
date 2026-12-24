namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// A NUL ends the text and the format for the C functions under jq's date builtins, measured on the Windows, Linux and
/// macOS builds of jq-1.8.2 (ADR-0211). The error's text was measured on Windows and Linux only.
/// </summary>
[TestClass]
public sealed class JqNulInDateTextTests
{
    [TestMethod]
    [DataRow("1425599621|strftime(\"a\\u0000b\")", JqDatePlatform.Windows, "\"a\"")]
    [DataRow("1425599621|strftime(\"a\\u0000b\")", JqDatePlatform.Linux, "\"a\"")]
    [DataRow("1425599621|strftime(\"a\\u0000b\")", JqDatePlatform.MacOS, "\"a\"")]
    [DataRow("1425599621|strftime(\"\\u0000\")", JqDatePlatform.MacOS, "\"\"")]
    [DataRow("1425599621|strftime(\"%\\u0000d\")", JqDatePlatform.Windows, ": strftime/1: unknown system failure")]
    [DataRow("1425599621|strftime(\"%\\u0000d\")", JqDatePlatform.Linux, "\"%\"")]
    [DataRow("1425599621|strftime(\"%\\u0000d\")", JqDatePlatform.MacOS, "\"%\"")]
    [DataRow("\"x\\u0000y\"|strptime(\"x\")", JqDatePlatform.Windows, "[1900,0,0,0,0,0,6,367]")]
    [DataRow("\"x\\u0000y\"|strptime(\"x\")", JqDatePlatform.Linux, "[1900,0,0,0,0,0,8,367]")]
    [DataRow("\"x\\u0000y\"|strptime(\"x\")", JqDatePlatform.MacOS, "[1900,0,0,0,0,0,6,-1]")]
    [DataRow("\"5\"|strptime(\"%d\\u0000z\")", JqDatePlatform.MacOS, "[1900,0,5,0,0,0,4,4]")]
    [DataRow("\"x\\u0000y\"|strptime(\"z\\u0000w\")", JqDatePlatform.Windows, ": date \"x\" does not match format \"z\"")]
    [DataRow("\"x\\u0000y\"|strptime(\"z\\u0000w\")", JqDatePlatform.Linux, ": date \"x\" does not match format \"z\"")]
    public void Run_TextOrFormatWithANul_EndsThere(string program, JqDatePlatform platform, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, FixedClock.Arizona, platform));
    }
}
