using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Strptime;

namespace Snip.Csvkit.Agate.UnitTests.Types.Strptime;

/// <summary>
/// Pins branches of <c>_strptime</c>'s group loop (<c>Lib/_strptime.py</c> lines 586-724) that a
/// matched pattern cannot reach.
/// </summary>
[TestClass]
public sealed class StrptimeFieldsTests
{
    [TestMethod]
    public void Set_NameNotInList_RaisesListIndexError()
    {
        // locale_time.a_weekday.index(...), line 653: list.index raises when the name is absent.
        StrptimeFields fields = new();
        Dictionary<string, string> found = new() { ["a"] = "xyz" };

        PythonException error = Assert.ThrowsExactly<PythonException>(() => fields.Set("a", found, StrptimeLocaleTime.Utc));

        Assert.AreEqual("list.index(x): x not in list", error.Message);
    }

    [TestMethod]
    public void Set_ZoneInNoSet_LeavesTzMinusOne()
    {
        // Lines 714-724: a name in neither timezone set leaves tz at -1.
        StrptimeFields fields = new();
        Dictionary<string, string> found = new() { ["Z"] = "nowhere" };

        fields.Set("Z", found, StrptimeLocaleTime.Utc);

        Assert.AreEqual(-1, fields.Tz);
    }

    [TestMethod]
    [DataRow(" 7 ", 7)]
    [DataRow("\u0663\u0661", 31)]
    public void ParseInt_Digits_IsPythonInt(string text, int value)
    {
        Assert.AreEqual(value, StrptimeFields.ParseInt(text));
    }
}
