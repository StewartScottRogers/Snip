namespace Snip.Ignore;

/// <summary>Pins only what does not depend on who runs the tests: nothing of that user is read or shown.</summary>
[TestClass]
public sealed class AccountHomeDirectoryTests
{
    [TestMethod]
    public void Find_ForWhoeverRunsThis_IsNullOrAFullPath()
    {
        bool isNullOrFull = AccountHomeDirectory.Find() is not string home || Path.IsPathFullyQualified(home);

        Assert.IsTrue(isNullOrFull);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void FindOnUnix_ForTheSuperuser_IsItsHomeDirectory() =>
        Assert.AreEqual(OperatingSystem.IsMacOS() ? "/var/root" : "/root", AccountHomeDirectory.FindOnUnix(0));

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void FindOnUnix_ForAUserWithoutAnAccount_IsNull() => Assert.IsNull(AccountHomeDirectory.FindOnUnix(3_999_999_999));
}
