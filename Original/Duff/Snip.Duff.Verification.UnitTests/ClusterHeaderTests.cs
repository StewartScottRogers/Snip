namespace Snip.Duff.Verification;

[TestClass]
public sealed class ClusterHeaderTests
{
    private static string Expand(string format, byte[]? digest = null)
    {
        using StringWriter output = new();
        ClusterHeader.Write(output, format, 3, 2, 12, digest ?? [0x0a, 0xff]);
        return output.ToString();
    }

    // duff 0.5.2 src/duff.c line 280: header_format = _("%n files in cluster %i (%s bytes)");
    [TestMethod]
    public void DefaultFormat_Thorough_IsDuffsThoroughFormat()
    {
        Assert.AreEqual("%n files in cluster %i (%s bytes)", ClusterHeader.DefaultFormat(true));
    }

    // duff 0.5.2 src/duff.c line 282: header_format = _("%n files in cluster %i (%s bytes, digest %d)");
    [TestMethod]
    public void DefaultFormat_NotThorough_IsDuffsDigestFormat()
    {
        Assert.AreEqual("%n files in cluster %i (%s bytes, digest %d)", ClusterHeader.DefaultFormat(false));
    }

    // duff 0.5.2 src/duffutil.c cluster_header_uses_digest: if (*c == 'c' || *c == 'd') return 1;
    [TestMethod]
    [DataRow("%d", true)]
    [DataRow("x %c", true)]
    [DataRow("%%d", false)]
    [DataRow("%n %i %s", false)]
    [DataRow("digest%", false)]
    [DataRow("", false)]
    public void UsesDigest_Format_IsTrueOnlyForPercentCOrD(string format, bool expected)
    {
        Assert.AreEqual(expected, ClusterHeader.UsesDigest(format));
    }

    // duff 0.5.2 src/duffutil.c print_cluster_header: %n count, %i index, %s size, %d digest as %02x.
    [TestMethod]
    public void Write_DefaultDigestFormat_ExpandsEveryEscape()
    {
        string header = Expand(ClusterHeader.DefaultDigestFormat);

        Assert.AreEqual("3 files in cluster 2 (12 bytes, digest 0aff)", header);
    }

    // duff 0.5.2 src/duffutil.c print_cluster_header: case 'c': case 'd': printf("%02x", digest[i]);
    [TestMethod]
    public void Write_PercentC_PrintsLowerCaseHexDigest()
    {
        string header = Expand("%c", [0xAB, 0x01]);

        Assert.AreEqual("ab01", header);
    }

    // duff 0.5.2 src/duffutil.c print_cluster_header: case '%': putchar('%');
    [TestMethod]
    public void Write_DoublePercent_PrintsOnePercent()
    {
        Assert.AreEqual("100%", Expand("100%%"));
    }

    // duff 0.5.2 src/duffutil.c print_cluster_header: if (isgraph(*c) || isspace(*c)) { putchar('%'); putchar(*c); }
    [TestMethod]
    [DataRow("%q", "%q")]
    [DataRow("%~", "%~")]
    [DataRow("% x", "% x")]
    [DataRow("%\tx", "%\tx")]
    [DataRow("%\rx", "%\rx")]
    public void Write_UnknownPrintableOrSpaceEscape_PrintsAsWritten(string format, string expected)
    {
        Assert.AreEqual(expected, Expand(format));
    }

    // duff 0.5.2 src/duffutil.c print_cluster_header: neither isgraph nor isspace prints nothing.
    [TestMethod]
    [DataRow("a%\u0001b", "ab")]
    [DataRow("a%\u007fb", "ab")]
    [DataRow("a%\u00e9b", "ab")]
    public void Write_UnknownControlOrNonAsciiEscape_PrintsNothing(string format, string expected)
    {
        Assert.AreEqual(expected, Expand(format));
    }

    // duff 0.5.2 src/duffutil.c print_cluster_header: case '\0': putchar('\n'); return;
    [TestMethod]
    public void Write_TrailingPercent_PrintsNewlineAndEnds()
    {
        Assert.AreEqual("size\n", Expand("size%"));
    }
}
