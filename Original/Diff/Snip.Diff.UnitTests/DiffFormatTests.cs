namespace Snip.Diff;

[TestClass]
public sealed class DiffFormatTests
{
    private const string Header = "--- a\t2026-03-04 05:06:07.000000000 +0000\n+++ b\t2026-03-04 05:06:07.000000000 +0000\n";

    [TestMethod]
    [DataRow("1\n2\n", "1\n3\n", "2c2\n< 2\n---\n> 3\n")]
    [DataRow("1\n", "1\n2\n3\n", "1a2,3\n> 2\n> 3\n")]
    [DataRow("1\n2\n3\n", "3\n", "1,2d0\n< 1\n< 2\n")]
    [DataRow("a\nb", "a\nb\n", "2c2\n< b\n\\ No newline at end of file\n---\n> b\n")]
    [DataRow("a\r\n", "a\n", "1c1\n< a\r\n---\n> a\n")]
    public void Normal_WritesEachRun(string old, string @new, string expected) =>
        Assert.AreEqual((1, expected, string.Empty), Files(old, @new).Run("a", "b"));

    [TestMethod]
    [DataRow("1\n2\n", "1\n3\n", "@@ -1,2 +1,2 @@\n 1\n-2\n+3\n")]
    [DataRow("", "1\n2\n", "@@ -0,0 +1,2 @@\n+1\n+2\n")]
    [DataRow("1\n2\n", "", "@@ -1,2 +0,0 @@\n-1\n-2\n")]
    [DataRow("1\n", "2\n", "@@ -1 +1 @@\n-1\n+2\n")]
    [DataRow("a\nb\nc", "x\nb\nc", "@@ -1,3 +1,3 @@\n-a\n+x\n b\n c\n\\ No newline at end of file\n")]
    public void Unified_WritesTheHeaderAndHunks(string old, string @new, string expected) =>
        Assert.AreEqual((1, Header + expected, string.Empty), Files(old, @new).Run("-u", "a", "b"));

    [TestMethod]
    [DataRow(17, "@@ -7,14 +7,14 @@")]
    [DataRow(18, "@@ -7,7 +7,7 @@;@@ -15,7 +15,7 @@")]
    public void Unified_JoinsRunsNoFurtherApartThanTwiceTheContext(int second, string expected)
    {
        string old = Numbers(line => $"{line}");
        string @new = Numbers(line => line == 10 || line == second ? "x" : $"{line}");

        string output = Files(old, @new).Run("-u", "a", "b").Output;

        Assert.AreEqual(expected, string.Join(';', output.Split('\n').Where(line => line.StartsWith("@@", StringComparison.Ordinal))));
    }

    [TestMethod]
    [DataRow("@@ -10 +10 @@", "-U0")]
    [DataRow("@@ -9,3 +9,3 @@", "-U", "1")]
    [DataRow("@@ -9,3 +9,3 @@", "--unified=1")]
    [DataRow("@@ -7,7 +7,7 @@", "--unified")]
    [DataRow("@@ -7,7 +7,7 @@", "--unified=")]
    [DataRow("@@ -5,11 +5,11 @@", "-U5", "-U1")]
    [DataRow("@@ -7,7 +7,7 @@", "-U1", "-u")]
    [DataRow("@@ -1,30 +1,30 @@", "-U", "99999999999999999999")]
    [DataRow("@@ -8,5 +8,5 @@", "-U", " +2")]
    public void Unified_ShowsTheLongestContextAsked(string expected, params string[] options)
    {
        DiffRun run = Files(Numbers(line => $"{line}"), Numbers(line => line == 10 ? "x" : $"{line}"));

        string output = run.Run([.. options, "a", "b"]).Output;

        Assert.AreEqual(expected, output.Split('\n')[2]);
    }

    [TestMethod]
    [DataRow]
    [DataRow("-u")]
    public void SameContents_WriteNothingAndEndWithZero(params string[] options) =>
        Assert.AreEqual((0, string.Empty, string.Empty), Files("1\n", "1\n").Run([.. options, "a", "b"]));

    [TestMethod]
    public void LongOutput_IsPassedOnInParts()
    {
        string old = string.Concat(Enumerable.Repeat("some line of text here\n", 5000));

        (int exitCode, string output, _) = Files(old, string.Empty).Run("a", "b");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("1,5000d0\n" + string.Concat(Enumerable.Repeat("< some line of text here\n", 5000)), output);
    }

    private static string Numbers(Func<int, string> line) => string.Concat(Enumerable.Range(1, 30).Select(number => line(number) + "\n"));

    private static DiffRun Files(string old, string @new) => new DiffRun().With("a", old).With("b", @new);
}
