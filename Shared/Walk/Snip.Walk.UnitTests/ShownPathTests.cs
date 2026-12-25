namespace Snip.Walk;

[TestClass]
public sealed class ShownPathTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("Z:", @"Z:s\a")]
    [DataRow("z:", @"z:s\a")]
    [DataRow(@"Z:\", @"Z:\s\a")]
    [DataRow("Z:.", @"Z:.\s\a")]
    [DataRow("Z:d", @"Z:d\s\a")]
    [DataRow("ab", @"ab\s\a")]
    [DataRow("./", @"./s\a")]
    [DataRow("", @"s\a")]
    public void Join_OnWindows_PutsNoSeparatorAfterABareDrive(string directory, string expected) =>
        Assert.AreEqual(expected, ShownPath.Join(directory, @"s\a"));

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Join_Elsewhere_PutsASeparatorAfterAFolderNamedLikeADrive() => Assert.AreEqual("Z:/a", ShownPath.Join("Z:", "a"));
}
