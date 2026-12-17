using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Types.Values;

/// <summary>
/// Pins agate's <c>DEFAULT_NULL_VALUES</c> and <c>DataType.__init__</c> (<c>base.py</c>, lines 4 and 14-15)
/// and csvkit 2.2.0's <c>get_column_types</c> null values (<c>csvkit/cli.py</c>, lines 352-358).
/// </summary>
[TestClass]
public sealed class AgateNullValuesTests
{
    [TestMethod]
    public void Default_IsAgatesSixValues()
    {
        CollectionAssert.AreEqual(new[] { "", "na", "n/a", "none", "null", "." }, AgateNullValues.Default.ToArray());
    }

    /// <summary>Each default null value, in any case and with whitespace around it, is <c>None</c> to every type.</summary>
    [TestMethod]
    [DataRow("")]
    [DataRow("  ")]
    [DataRow("NA")]
    [DataRow(" n/A ")]
    [DataRow("None")]
    [DataRow("NULL")]
    [DataRow(".")]
    public void DefaultNullValue_CastsToNoneInBooleanNumberAndText(string value)
    {
        Assert.IsNull(new AgateBoolean().Cast(value));
        Assert.IsNull(new AgateNumber().Cast(value));
        Assert.IsNull(new AgateText().Cast(value));
    }

    /// <summary><c>--blanks</c> gives <c>{'null_values': []}</c> (line 354), so nothing is null.</summary>
    [TestMethod]
    public void FromCsvkitArguments_Blanks_IsEmpty()
    {
        IReadOnlyList<string> values = AgateNullValues.FromCsvkitArguments(true, []);

        Assert.AreEqual(0, values.Count);
        Assert.AreEqual(string.Empty, new AgateText(nullValues: values).Cast(string.Empty));
        Assert.AreEqual("NA", new AgateText(nullValues: values).Cast("NA"));
        AgateCastException error = Assert.ThrowsExactly<AgateCastException>(() => new AgateBoolean(nullValues: values).Cast(string.Empty));
        Assert.AreEqual("Can not convert value  to bool.", error.Message);
        Assert.IsFalse(new AgateNumber(nullValues: values).Test(string.Empty));
    }

    /// <summary><c>--null-value</c> appends to the list (line 358), and <c>DataType.__init__</c> lowers it (line 15).</summary>
    [TestMethod]
    public void FromCsvkitArguments_NullValue_IsAppendedAndLowered()
    {
        IReadOnlyList<string> values = AgateNullValues.FromCsvkitArguments(false, ["NIL", "-"]);
        AgateText text = new(nullValues: values);

        CollectionAssert.AreEqual(new[] { "", "na", "n/a", "none", "null", ".", "NIL", "-" }, values.ToArray());
        CollectionAssert.AreEqual(new[] { "", "na", "n/a", "none", "null", ".", "nil", "-" }, text.NullValues.ToArray());
        Assert.IsNull(text.Cast(" Nil "));
        Assert.IsNull(new AgateNumber(nullValues: values).Cast("-"));
        CollectionAssert.AreEqual(new[] { "x" }, AgateNullValues.FromCsvkitArguments(true, ["x"]).ToArray());
    }

    [TestMethod]
    public void FromCsvkitArguments_NullList_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => AgateNullValues.FromCsvkitArguments(false, null!));
    }
}
