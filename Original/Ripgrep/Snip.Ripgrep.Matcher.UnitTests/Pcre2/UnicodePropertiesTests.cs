namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>Scripts, bidirectional classes and binary properties. What each expected match was measured with is rg 16.0.0.</summary>
[TestClass]
public sealed class UnicodePropertiesTests
{
    // alpha, the middle dot and the combining perispomeni that Greek shares, a, a Deseret capital, and a right-to-left mark.
    private const string Text = "\u03B1\u00B7\u0342a\uD801\uDC00\u200F";

    [TestMethod]
    [DataRow("\\p{Greek}", "<\u03B1><\u00B7><\u0342>")]
    [DataRow("\\p{ g r_e-k }", "<\u03B1><\u00B7><\u0342>")]
    [DataRow("\\p{scx:Greek}", "<\u03B1><\u00B7><\u0342>")]
    [DataRow("\\p{script_extensions=Grek}", "<\u03B1><\u00B7><\u0342>")]
    [DataRow("\\p{sc:Greek}", "<\u03B1>")]
    [DataRow("\\p{script:Greek}", "<\u03B1>")]
    [DataRow("\\p{Common}", "<\u00B7><\u200F>")]
    [DataRow("\\p{Inherited}", "<\u0342>")]
    [DataRow("\\p{Deseret}", "<\uD801\uDC00>")]
    [DataRow("\\P{Greek}", "<a><\uD801\uDC00><\u200F>")]
    [DataRow("\\p{^Greek}", "<a><\uD801\uDC00><\u200F>")]
    [DataRow("[^\\p{Greek}a]", "<\uD801\uDC00><\u200F>")]
    [DataRow("[\\p{Greek}\\p{Greek}a]", "<\u03B1><\u00B7><\u0342><a>")]
    [DataRow("\\p{bc:R}", "<\u200F>")]
    [DataRow("\\p{bidi_class:NSM}", "<\u0342>")]
    [DataRow("\\p{bc:control}", "<\u200F>")]
    [DataRow("\\p{bc:c}", "<\u200F>")]
    [DataRow("\\p{scx:Common}", "<\u00B7><\u200F>")]
    [DataRow("\\p{scx:Inherited}", "<\u0342>")]
    [DataRow("\\p{Bidi_Control}", "<\u200F>")]
    [DataRow("\\p{Alphabetic}", "<\u03B1><a><\uD801\uDC00>")]
    [DataRow("\\p{Upper}", "<\uD801\uDC00>")]
    public void Find_Property_FindsWhatRgFinds(string pattern, string expected) => Assert.AreEqual(expected, Pcre2Run.Of("", pattern, Text));

    [TestMethod]
    [DataRow("\\p{Lower}", "<\u03B1><a>")]
    [DataRow("\\p{sc:Deseret}", "<\uD801\uDC00>")]
    public void Find_PropertyWithCaseIgnored_IsNotFolded(string pattern, string expected) => Assert.AreEqual(expected, Pcre2Run.Of("-i", pattern, Text));

    [TestMethod]
    [DataRow("\\p{gc:Greek}")]
    [DataRow("\\p{bc:Greek}")]
    [DataRow("\\p{sc:Alphabetic}")]
    [DataRow("\\p{bn}")]
    public void Build_NameThatIsNotOfItsKind_IsUnknown(string pattern) => StringAssert.Contains(Pcre2Run.Of("", pattern, "a"), "unknown property after \\P or \\p");

    [TestMethod]
    public void Find_EveryNameOfEverySet_IsKnownAndHoldsNoSurrogate()
    {
        foreach ((UnicodePropertyKind kind, string names, _, _) in UnicodePropertyData.Sets)
        {
            string prefix = kind switch
            {
                UnicodePropertyKind.Script => "sc:",
                UnicodePropertyKind.ScriptExtensions => "scx:",
                UnicodePropertyKind.BidiClass => "bc:",
                _ => string.Empty,
            };
            foreach (string name in names.Split(' '))
            {
                CharacterClass? found = UnicodeProperties.Find(prefix + name);

                Assert.IsNotNull(found, prefix + name);
                Assert.IsFalse(found.Set.Contains(0xD800) || found.Set.Contains(0xDFFF), prefix + name);
            }
        }
    }

    [TestMethod]
    [Timeout(60000, CooperativeCancellation = true)]
    public void Find_AClassThatNamesAPropertyManyThousandTimes_Finishes()
    {
        string pattern = $"[{string.Concat(Enumerable.Repeat("\\p{Unknown}\\P{Greek}\\p{Alphabetic}", 3000))}]+";

        Assert.AreEqual("<a>", Pcre2Run.Of("", pattern, "a"));
    }

    [TestMethod]
    [Timeout(60000, CooperativeCancellation = true)]
    public void Build_MoreClassesThanSnipWrites_IsRefused()
    {
        string pattern = string.Concat(Enumerable.Repeat("\\p{Alphabetic}", 3001));

        StringAssert.Contains(Pcre2Run.Of("", pattern, "a"), "snip search does not support more than 3000 classes");
    }
}
