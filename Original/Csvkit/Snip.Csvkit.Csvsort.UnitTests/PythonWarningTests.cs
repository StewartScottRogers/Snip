namespace Snip.Csvkit.Csvsort.UnitTests;

/// <summary>The warning text, pinned from CPython 3.14's <c>warnings._formatwarnmsg_impl</c>.</summary>
[TestClass]
public sealed class PythonWarningTests
{
    [TestMethod]
    public void Format_Message_WritesLocationCategoryMessageAndSourceLine()
    {
        PythonWarning warning = new("agate/x.py", 7, "RuntimeWarning", "warn()");

        string text = warning.Format("Careful.");

        Assert.AreEqual("agate/x.py:7: RuntimeWarning: Careful.\n  warn()\n", text);
    }
}
