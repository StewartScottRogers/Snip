using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.UnitTests.Table;

/// <summary>Python's <c>default</c> warning action (CPython 3.14 <c>Lib/warnings.py</c>): one showing per warning and location.</summary>
[TestClass]
public sealed class AgateWarningsTests
{
    [TestMethod]
    public void Warn_SameWarningTwice_IsShownOnce()
    {
        using StringWriter error = new();
        AgateWarnings warnings = new(error, ignoreColumnNamesNotSpecified: false);

        warnings.Warn(AgateWarningLocation.UnnamedColumn, "UnnamedColumnWarning", "m");
        warnings.Warn(AgateWarningLocation.UnnamedColumn, "UnnamedColumnWarning", "m");
        warnings.Warn(AgateWarningLocation.DuplicateColumn, "UnnamedColumnWarning", "m");

        Assert.AreEqual(
            "agate/utils.py:272: UnnamedColumnWarning: m\n  warn_unnamed_column(i, new_value)\n"
            + "agate/utils.py:288: UnnamedColumnWarning: m\n  warn_duplicate_column(new_value, final_value)\n",
            error.ToString());
    }

    [TestMethod]
    public void Warn_ColumnNamesNotSpecifiedUnderNoHeaderRow_IsIgnored()
    {
        using StringWriter error = new();
        AgateWarnings warnings = new(error, ignoreColumnNamesNotSpecified: true);

        warnings.Warn(AgateWarningLocation.FromCsvTable, "RuntimeWarning", "Column names not specified. \"('a',)\" will be used as names.");
        warnings.Warn(AgateWarningLocation.FromCsvSniff, "RuntimeWarning", "Error sniffing CSV dialect: x");

        Assert.AreEqual("agate/table/from_csv.py:83: RuntimeWarning: Error sniffing CSV dialect: x\n  kwargs['dialect'] = csv.Sniffer().sniff(sample)\n", error.ToString());
    }
}
