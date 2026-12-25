namespace Snip.Bat.Wildcards;

/// <summary>Each argument is written in brackets, and a pattern behind it. The cases with quotes are wild 2.2.1's own (src/lib.rs, MIT).</summary>
[TestClass]
public sealed class WindowsCommandLineReaderTests
{
    [TestMethod]
    [DataRow("", "")]
    [DataRow(" \t", "")]
    [DataRow("a b\tc", "[a][b][c]")]
    [DataRow("*.txt \"*.txt\"", "[*.txt]*.txt [*.txt]")]
    [DataRow("c*\"a*\"b*", "[c*a*b*]c*a[*]b*")]
    [DataRow("\"[x]\"*", "[[x]*][[]x[]]* ")]
    [DataRow("\"a b\"?", "[a b?]a b? ")]
    [DataRow("\"\" x", "[][x]")]
    [DataRow("\"quo\\\"ted\"", "[quo\"ted]")]
    [DataRow("\"quo\"\"ted?", "[quo\"ted?]quo\"ted? ")]
    [DataRow("unquo\"\"ted", "[unquoted]")]
    [DataRow("\"\"\"\"", "[\"]")]
    [DataRow("\"a b", "[a b]")]
    [DataRow("a\\\\\\ x", "[a\\\\\\][x]")]
    [DataRow("a\\b\\", "[a\\b\\]")]
    [DataRow("\"a\\ b\"", "[a\\ b]")]
    [DataRow("\\\\\\\\\"a\"", "[\\\\a]")]
    [DataRow("\\\\\\\"[a-z]", "[\\\"[a-z]]\\\"[a-z] ")]
    [DataRow("\"a\\\\\"b", "[a\\][b]", DisplayName = "a quote behind paired backslashes ends the argument")]
    [DataRow("\"a\"\\\"b\"", "[a\\b]", DisplayName = "a backslash behind a closing quote escapes nothing")]
    public void Next_CommandLine_GivesArgumentsAndPatterns(string line, string expected)
    {
        WindowsCommandLineReader reader = new(line);
        string found = string.Empty;
        while (reader.Next() is CommandLineArgument argument)
        {
            found += $"[{argument.Text}]" + (argument.Pattern is string pattern ? pattern + " " : string.Empty);
        }

        Assert.AreEqual(expected.TrimEnd(), found.TrimEnd());
    }
}
