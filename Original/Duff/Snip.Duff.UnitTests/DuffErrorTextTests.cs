namespace Snip.Duff;

[TestClass]
public sealed class DuffErrorTextTests
{
    [TestMethod]
    public void Describe_MapsNotFoundAndAccessToStrerrorText()
    {
        Assert.AreEqual("No such file or directory", DuffErrorText.Describe(new FileNotFoundException()));
        Assert.AreEqual("No such file or directory", DuffErrorText.Describe(new DirectoryNotFoundException()));
        Assert.AreEqual("No such file or directory", DuffErrorText.Describe(new IOException("x", unchecked((int)0x80070002))));
        Assert.AreEqual("No such file or directory", DuffErrorText.Describe(new IOException("x", unchecked((int)0x80070003))));
        Assert.AreEqual("Permission denied", DuffErrorText.Describe(new UnauthorizedAccessException()));
    }

    [TestMethod]
    public void Describe_DotNetsOwnErrors_KeepTheirMessage() =>
        Assert.AreEqual("The disk is a fake.", DuffErrorText.Describe(new IOException("The disk is a fake.", unchecked((int)0x80131620))));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(32)]
    [DataRow(53)]
    [DataRow(87)]
    [DataRow(123)]
    [DataRow(206)]
    public void Describe_AWin32Error_IsTheSystemsTextWithoutThePath(int number)
    {
        string text = DuffErrorText.Describe(new IOException(@"Reason. : 'Q:\full\path'", unchecked((int)0x80070000) | number));

        Assert.AreEqual(new System.ComponentModel.Win32Exception(number).Message, text);
        Assert.IsFalse(text.Contains(@"Q:\full\path", StringComparison.Ordinal), text);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Describe_AnErrno_IsStrerrorsTextWithoutThePath() =>
        Assert.AreEqual("Input/output error", DuffErrorText.Describe(new IOException("Input/output error : '/full/path'", 5)));

    [TestMethod]
    [DataRow(unchecked((int)0x8007007B), true, 123)]
    [DataRow(5, true, null)]
    [DataRow(unchecked((int)0x80131620), true, null)]
    [DataRow(5, false, 5)]
    [DataRow(unchecked((int)0x800700CE), false, null)]
    public void SystemErrorNumber_IsFoundWhereThePlatformPutsIt(int result, bool isWindows, int? expected) =>
        Assert.AreEqual(expected, DuffErrorText.SystemErrorNumber(result, isWindows));
}
