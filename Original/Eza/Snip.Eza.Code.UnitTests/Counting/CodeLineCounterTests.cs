namespace Snip.Eza.Code.Counting;

/// <summary>Pins <see cref="CodeLineCounter"/> to the counts eza 0.23.5 printed for each text with <c>--code=lines</c>.</summary>
[TestClass]
public sealed class CodeLineCounterTests
{
    [TestMethod]
    public void Count_Cancelled_Throws() =>
        Assert.ThrowsExactly<OperationCanceledException>(
            () => CodeLineCounter.Count("fn main() {}\n", CodeLanguages.Of("a.rs")!.Comments, new CancellationToken(canceled: true)));

    [TestMethod]
    [DataRow("a.c", "", 0, 0, 0)]
    [DataRow("a.c", "\n", 0, 0, 1)]
    [DataRow("a.c", "a\nb", 2, 0, 0)]
    [DataRow("a.c", "a\n\n", 1, 0, 1)]
    [DataRow("a.c", "a\n  ", 1, 0, 1)]
    [DataRow("a.c", "a\n   \n\t\n\r\n\nb", 2, 0, 4)]
    [DataRow("a.c", "\f\n\v\na", 1, 0, 2)]
    [DataRow("a.c", "\u00a0\n\u3000\n\u0085\n\u2028\na", 1, 0, 4)]
    [DataRow("a.c", "\u200b\n\0\n\u001f\n\ufeff\n", 4, 0, 0)]
    [DataRow("a.c", "a\rb\r// c\rd", 1, 0, 0)]
    [DataRow("a.c", "\ufeff// x\na", 2, 0, 0)]
    public void Count_WhiteSpaceAndLineEnds_CountsAsEza(string fileName, string text, long code, long comments, long blanks) =>
        AssertCounts(fileName, text, code, comments, blanks);

    [TestMethod]
    [DataRow("a.c", "   // x\n\t/// x\n", 0, 2, 0)]
    [DataRow("a.c", "a // x\n", 1, 0, 0)]
    [DataRow("a.c", "/* a */\nx", 1, 1, 0)]
    [DataRow("a.c", "/* a */ x\ny", 2, 0, 0)]
    [DataRow("a.c", "/*\na */ x\ny", 2, 1, 0)]
    [DataRow("a.c", "x /*\nfoo\n*/\nbar", 2, 2, 0)]
    [DataRow("a.c", "/* a */ /* b\nfoo\n*/\nbar", 1, 3, 0)]
    [DataRow("a.c", "/* /*\n*/\nfoo\n*/\nbar", 3, 2, 0)]
    [DataRow("a.c", "/*/\nfoo\n*/\nbar", 1, 3, 0)]
    [DataRow("a.c", "/*\n\n*/\nbar", 1, 3, 0)]
    [DataRow("a.c", "/*\nfoo\n\nbar", 0, 4, 0)]
    [DataRow("a.c", "// /*\nfoo\n*/\nbar", 3, 1, 0)]
    [DataRow("a.c", "x // /*\nfoo\n*/\nbar", 4, 0, 0)]
    [DataRow("a.c", "x//*\nfoo\n*/\nbar", 4, 0, 0)]
    [DataRow("a.c", "/*\n\"*/\"\nfoo\n", 2, 1, 0)]
    [DataRow("a.c", "/* a\n*/ // x\nbar", 1, 2, 0)]
    [DataRow("a.c", "/* a */\u00a0\na", 1, 1, 0)]
    [DataRow("a.c", "/*\r\nfoo\r\n*/\r\n\r\nbar\r\n// x\r\n", 1, 4, 1)]
    public void Count_CommentsInC_CountsAsEza(string fileName, string text, long code, long comments, long blanks) =>
        AssertCounts(fileName, text, code, comments, blanks);

    [TestMethod]
    [DataRow("a.c", "x = \"/*\";\nfoo\n*/\nbar", 4, 0, 0)]
    [DataRow("a.c", "x = \"\\\"/*\";\nfoo\n*/\nbar", 4, 0, 0)]
    [DataRow("a.c", "x = \"\\\\\" /*\";\nfoo\n*/\nbar", 2, 2, 0)]
    [DataRow("a.c", "x = \"abc /*\nfoo\n*/\nbar", 4, 0, 0)]
    [DataRow("a.c", "x \"abc\\\n/*\nfoo\n*/", 1, 3, 0)]
    [DataRow("a.c", "x = '/*';\nfoo\n*/\nbar", 2, 2, 0)]
    [DataRow("a.c", "x = `/*`;\nfoo\n*/\nbar", 2, 2, 0)]
    [DataRow("a.c", "x '\"' /*\nfoo\n*/\nbar", 4, 0, 0)]
    [DataRow("a.c", "x \"//\" /*\nfoo\n*/\nbar", 2, 2, 0)]
    [DataRow("a.c", "x \\\" /*\nfoo\n*/\nbar", 4, 0, 0)]
    public void Count_StringsInC_CountsAsEza(string fileName, string text, long code, long comments, long blanks) =>
        AssertCounts(fileName, text, code, comments, blanks);

    [TestMethod]
    [DataRow("a.py", "\"\"\"\nfoo\n\"\"\"\nbar", 1, 3, 0)]
    [DataRow("a.py", "x = \"\"\"\nfoo\n\"\"\"\nbar", 2, 2, 0)]
    [DataRow("a.py", "'''\n\"\"\"\nfoo\n'''\nbar", 1, 4, 0)]
    [DataRow("a.py", "x = '\"\"\"'\nfoo\nbar", 1, 2, 0)]
    [DataRow("a.py", "# \"\"\"\nfoo\nbar", 2, 1, 0)]
    [DataRow("a.rb", "=begin x\nfoo\n=end x\nbar", 2, 2, 0)]
    [DataRow("a.rb", "=BEGIN\nfoo\n=END\nbar", 4, 0, 0)]
    [DataRow("a.pl", "x =pod\nfoo\n=cut\nbar", 2, 2, 0)]
    [DataRow("a.pl", "=head1\nfoo\n=cut\nbar", 4, 0, 0)]
    [DataRow("a.ps1", "<# <#\n#>\nfoo\n#>\nbar", 2, 3, 0)]
    [DataRow("a.lua", "--[[\nfoo\n]]\nbar", 3, 1, 0)]
    [DataRow("a.jl", "#=\nfoo\n=#\nbar", 3, 1, 0)]
    [DataRow("a.scm", "#|\nfoo\n|#\n; x\nbar", 1, 4, 0)]
    [DataRow("a.hs", "{-\nfoo\n-}\n-- x\nbar", 1, 4, 0)]
    [DataRow("a.fs", "(*\nfoo\n*)\n// x\nbar", 1, 4, 0)]
    [DataRow("a.ml", "(*\nfoo\n*)\n// x\nbar", 2, 3, 0)]
    [DataRow("a.html", "<!--\nfoo --> x\n// x\nbar", 3, 1, 0)]
    [DataRow("a.css", "// x\n/* x */\n", 1, 1, 0)]
    [DataRow("a.nix", "# x\n/* x */\n// x\n", 1, 2, 0)]
    [DataRow("a.php", "<?php\n# a\n// b\n/* c */\n", 1, 3, 0)]
    [DataRow("a.sql", "-- x\n/* x */\n# x\n", 1, 2, 0)]
    [DataRow("a.vim", "\" x\nx \"y\n", 1, 1, 0)]
    [DataRow("a.tex", "% x\n\\begin{comment}\n", 1, 1, 0)]
    [DataRow("a.asm", "; x\n# x\n/* x */\n", 2, 1, 0)]
    [DataRow("a.zig", "// x\n/* x */\n", 1, 1, 0)]
    [DataRow("a.json", "// x\n# x\n", 2, 0, 0)]
    [DataRow("a.md", "# T\n\n<!-- x -->\n", 2, 0, 1)]
    [DataRow("a.sh", "#!/bin/sh\nx\n", 1, 1, 0)]
    public void Count_CommentsOfOtherLanguages_CountsAsEza(string fileName, string text, long code, long comments, long blanks) =>
        AssertCounts(fileName, text, code, comments, blanks);

    private static void AssertCounts(string fileName, string text, long code, long comments, long blanks)
    {
        CodeLineCounts counts = CodeLineCounter.Count(text, CodeLanguages.Of(fileName)!.Comments);

        Assert.AreEqual(new CodeLineCounts(code, comments, blanks), counts);
        Assert.AreEqual(code + comments + blanks, counts.Lines);
    }
}
