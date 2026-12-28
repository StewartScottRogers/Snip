namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// <c>%x</c> as jq-1.8.2's macOS build writes and reads it in the locales measured on macOS 26, C and
/// <c>en_US.UTF-8</c> (ADR-0211).
/// </summary>
[TestClass]
public sealed class JqAppleLocaleTests
{
    [TestMethod]
    [DataRow("en_US.UTF-8", "1425599621 | strftime(\"%x|%Ex|%D|%c\")", "\"03/05/2015|03/05/2015|03/05/15|Thu Mar  5 23:53:41 2015\"")]
    [DataRow("C", "1425599621 | strftime(\"%x|%Ex\")", "\"03/05/15|03/05/15\"")]
    [DataRow(null, "1425599621 | strftime(\"%x\")", "\"03/05/15\"")]
    [DataRow("en_US.UTF-8", "\"03/05/2015\" | strptime(\"%x\")", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("en_US.UTF-8", "\"03/05/15\" | strptime(\"%Ex\")", "[15,2,5,0,0,0,4,63]")]
    [DataRow("C", "\"03/05/15\" | strptime(\"%x\")", "[2015,2,5,0,0,0,4,63]")]
    public void PercentX_InALocale_IsItsDate(string? locale, string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, platform: JqDatePlatform.MacOS, timeLocale: locale));
    }

    [TestMethod]
    [DataRow(JqDatePlatform.Linux)]
    [DataRow(JqDatePlatform.Windows)]
    public void PercentX_OnAnotherPlatform_IsNotChangedByTheLocale(JqDatePlatform platform)
    {
        const string Program = "1425599621 | strftime(\"%x\")";

        Assert.AreEqual(DateProgramRunner.Run(Program, platform: platform), DateProgramRunner.Run(Program, platform: platform, timeLocale: "en_US.UTF-8"));
    }

    [TestMethod]
    [DataRow("a", "b", "c", "a")]
    [DataRow(null, "b", "c", "b")]
    [DataRow("", "", "c", "c")]
    [DataRow(null, null, null, null)]
    [DataRow("", null, "", null)]
    public void FromVariables_TakesTheFirstSetAndNotEmpty(string? lcAll, string? lcTime, string? lang, string? expected)
    {
        Assert.AreEqual(expected, JqTimeLocale.FromVariables(lcAll, lcTime, lang));
    }
}
