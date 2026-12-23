using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvgrep.UnitTests;

/// <summary>
/// <see cref="CsvgrepTool"/> against csvkit 2.2.0's <c>csvkit/utilities/csvgrep.py</c> and <c>csvkit/grep.py</c>:
/// each option on <see cref="CsvgrepRunner.PeopleCsv"/>, each <c>argparser.error</c> and the exception handler.
/// </summary>
[TestClass]
public sealed class CsvgrepToolTests
{
    private const string Header = "name,city,age\n";

    [TestMethod]
    public void Run_MatchByColumnName_WritesTheHeaderAndTheRowsContainingTheString()
    {
        // csvgrep.py line 71: a plain -m pattern is tested with `pattern in value` (grep.py line 121).
        (int exitCode, string output, string error) = CsvgrepRunner.Run(["-c", "city", "-m", "Paris", "people.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(Header + "Alice,Paris,30\nCarol,Paris,41\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_RegexByColumnNumber_WritesTheRowsTheRegexSearchFinds()
    {
        // csvgrep.py line 64 and grep.py line 131: pattern.search(value).
        (int exitCode, string output, _) = CsvgrepRunner.Run(["-c", "2", "-r", "^L", "people.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(Header + "Bob,London,25\n", output);
    }

    [TestMethod]
    public void Run_MatchFile_MatchesCellsEqualToALineStrippedOfTrailingWhitespace()
    {
        // csvgrep.py lines 65-70: {line.rstrip() for line in matchfile}, then `x in lines`.
        Dictionary<string, byte[]> files = new() { ["names.txt"] = Encoding.UTF8.GetBytes("Bob  \r\nDa\nDan") };

        (int exitCode, string output, _) = CsvgrepRunner.Run(["-c", "name", "-f", "names.txt", "people.csv"], files: files);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(Header + "Bob,London,25\nDan,,25\n", output);
    }

    [TestMethod]
    public void Run_MatchFileFromStandardInput_ReadsTheLinesFromStandardInput()
    {
        // FileType('r') opens sys.stdin for '-'.
        (int exitCode, string output, _) = CsvgrepRunner.Run(["-c", "1", "--file", "-", "people.csv"], "Carol\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(Header + "Carol,Paris,41\n", output);
    }

    [TestMethod]
    public void Run_InvertMatch_WritesTheRowsThatDoNotMatch()
    {
        (int exitCode, string output, _) = CsvgrepRunner.Run(["-c", "city", "-m", "Paris", "-i", "people.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(Header + "Bob,London,25\nDan,,25\n", output);
    }

    [TestMethod]
    public void Run_SeveralColumns_NeedsEveryColumnToMatch()
    {
        (_, string output, _) = CsvgrepRunner.Run(["-c", "name,city", "-m", "o", "people.csv"]);

        Assert.AreEqual(Header + "Bob,London,25\n", output);
    }

    [TestMethod]
    public void Run_AnyMatch_NeedsOneColumnToMatch()
    {
        (_, string output, _) = CsvgrepRunner.Run(["-c", "name,city", "-m", "o", "--any-match", "people.csv"]);

        Assert.AreEqual(Header + "Bob,London,25\nCarol,Paris,41\n", output);
    }

    [TestMethod]
    public void Run_Names_ListsTheColumnsAndIgnoresTheMissingSearchOptions()
    {
        // csvgrep.py lines 44-46 come before the -c and pattern checks.
        (int exitCode, string output, _) = CsvgrepRunner.Run(["-n", "people.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("  1: name\n  2: city\n  3: age\n", output);
    }

    [TestMethod]
    public void Run_NamesWithNoHeaderRow_ReportsRequiredHeaderError()
    {
        (int exitCode, _, string error) = CsvgrepRunner.Run(["--names", "-H", "people.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("RequiredHeaderError: You cannot use --no-header-row with the -n or --names options.\n", error);
    }

    [TestMethod]
    public void Run_LineNumbers_MovesTheLineNumbersToTheReader()
    {
        // csvgrep.py lines 59-61: the reader puts a line_numbers column first, the writer adds none.
        (_, string output, _) = CsvgrepRunner.Run(["-c", "city", "-m", "Paris", "-l", "people.csv"]);

        Assert.AreEqual("line_numbers,name,city,age\n1,Alice,Paris,30\n3,Carol,Paris,41\n", output);
    }

    [TestMethod]
    public void Run_NoHeaderRow_SearchesTheFirstRowAndWritesLetterNames()
    {
        (_, string output, _) = CsvgrepRunner.Run(["-c", "1", "-m", "name", "-H", "people.csv"]);

        Assert.AreEqual("a,b,c\nname,city,age\n", output);
    }

    [TestMethod]
    public void Run_ShortRow_TestsTheMissingCellAsAnEmptyString()
    {
        // grep.py lines 65-68: an IndexError reads as ''.
        (_, string output, _) = CsvgrepRunner.Run(["-c", "b", "-r", "^$"], "a,b\n1\n2,x\n");

        Assert.AreEqual("a,b\n1\n", output);
    }

    [TestMethod]
    public void Run_EmptyMatch_TestsNothingSoEveryRowPasses()
    {
        // grep.py line 93: standardize_patterns drops a false pattern.
        (_, string output, _) = CsvgrepRunner.Run(["-c", "city", "-m", string.Empty, "people.csv"]);

        Assert.AreEqual(CsvgrepRunner.PeopleCsv, output);
    }

    [TestMethod]
    public void Run_EmptyRegexWithoutMatch_TestsNothingSoEveryRowPasses()
    {
        // csvgrep.py line 63: an empty -r is false, so the pattern is -m, here None.
        (_, string output, _) = CsvgrepRunner.Run(["-c", "city", "-r", string.Empty, "-i", "people.csv"]);

        Assert.AreEqual(Header, output);
    }

    [TestMethod]
    public void Run_RegexAndMatch_UsesTheRegex()
    {
        (_, string output, _) = CsvgrepRunner.Run(["-c", "age", "-r", "^4", "-m", "25", "people.csv"]);

        Assert.AreEqual(Header + "Carol,Paris,41\n", output);
    }

    [TestMethod]
    public void Run_MatchFileWithABlankLine_MatchesEmptyCells()
    {
        // "   ".rstrip() is '', which equals an empty cell.
        Dictionary<string, byte[]> files = new() { ["blank.txt"] = Encoding.UTF8.GetBytes("   \n") };

        (_, string output, _) = CsvgrepRunner.Run(["-c", "city", "-f", "blank.txt", "people.csv"], files: files);

        Assert.AreEqual(Header + "Dan,,25\n", output);
    }

    [TestMethod]
    public void Run_MatchFileAndMatch_UsesTheMatchFile()
    {
        Dictionary<string, byte[]> files = new() { ["ages.txt"] = Encoding.UTF8.GetBytes("30\n") };

        (_, string output, _) = CsvgrepRunner.Run(["-c", "age", "-f", "ages.txt", "-m", "25", "people.csv"], files: files);

        Assert.AreEqual(Header + "Alice,Paris,30\n", output);
    }

    [TestMethod]
    public void Run_DelimiterAndSkipLines_ReadTheInputAsTheCommonOptionsSay()
    {
        (_, string output, _) = CsvgrepRunner.Run(["-d", ";", "-K", "1", "-c", "x", "-m", "2"], "junk\nx;y\n1;a\n2;b\n");

        Assert.AreEqual("x,y\n2,b\n", output);
    }

    [TestMethod]
    public void Run_AddBom_WritesTheByteOrderMarkFirst()
    {
        (_, string output, _) = CsvgrepRunner.Run(["--add-bom", "-c", "1", "-m", "Dan", "people.csv"]);

        Assert.AreEqual("\uFEFF" + Header + "Dan,,25\n", output);
    }

    [TestMethod]
    public void Run_NoFileAndATerminal_WritesTheWaitingMessage()
    {
        (_, string output, string error) = CsvgrepRunner.Run(["-c", "1", "-m", "1"], "a\n1\n", standardInputIsTerminal: true);

        Assert.AreEqual("a\n1\n", output);
        Assert.AreEqual("No input file or piped data provided. Waiting for standard input:\n", error);
    }

    [TestMethod]
    [DataRow(new[] { "-m", "x", "people.csv" }, CsvgrepArguments.NoColumnsMessage)]
    [DataRow(new[] { "-c", "", "-m", "x", "people.csv" }, CsvgrepArguments.NoColumnsMessage)]
    [DataRow(new[] { "-c", "1", "people.csv" }, CsvgrepArguments.NoPatternMessage)]
    public void Run_ArgumentErrorCheck_WritesUsageAndTheErrorAndExitsTwo(string[] arguments, string message)
    {
        // csvgrep.py lines 51-55: argparser.error.
        (int exitCode, string output, string error) = CsvgrepRunner.Run(arguments);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.StartsWith("usage: csvgrep ", error);
        Assert.EndsWith($"\ncsvgrep: error: {message}\n", error);
    }

    [TestMethod]
    public void Run_Version_PrintsTheToolNameAndVersion()
    {
        (int exitCode, string output, _) = CsvgrepRunner.Run(["-V"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("csvgrep 2.2.0\n", output);
    }

    [TestMethod]
    public void Run_Help_ListsCsvgrepsOwnOptions()
    {
        (int exitCode, string output, _) = CsvgrepRunner.Run(["-h"]);

        Assert.AreEqual(0, exitCode);
        Assert.Contains(CsvgrepArguments.Description, output);
        Assert.Contains("-f, --file MATCHFILE  A path to a file.", output);
        Assert.Contains("-a, --any-match", output);
    }

    [TestMethod]
    public void Run_MissingMatchFile_IsAnArgumentError()
    {
        // CPython 3.14 FileType.__call__: "can't open '%(filename)s': %(error)s".
        (int exitCode, _, string error) = CsvgrepRunner.Run(["-n", "-f", "missing.txt", "people.csv"]);

        Assert.AreEqual(2, exitCode);
        Assert.EndsWith("\ncsvgrep: error: argument -f/--file: can't open 'missing.txt': [Errno 2] No such file or directory: 'missing.txt'\n", error);
    }

    [TestMethod]
    public void Run_UnreadableMatchFile_IsAPermissionError()
    {
        (int exitCode, _, string error) = CsvgrepRunner.Run(["-c", "1", "-f", "locked.txt", "people.csv"], openFile: _ => throw new UnauthorizedAccessException());

        Assert.AreEqual(2, exitCode);
        Assert.EndsWith("argument -f/--file: can't open 'locked.txt': [Errno 13] Permission denied: 'locked.txt'\n", error);
    }

    [TestMethod]
    [DataRow("q*.txt", 123, "[Errno 22] Invalid argument: 'q*.txt'", DisplayName = "ERROR_INVALID_NAME, a wildcard that matched nothing")]
    [DataRow("a\u0001\tb", 123, "[Errno 22] Invalid argument: 'a\\x01\\tb'", DisplayName = "ERROR_INVALID_NAME, control characters: only the repr escapes them")]
    [DataRow("locked.txt", 32, "[Errno 13] Permission denied: 'locked.txt'", DisplayName = "ERROR_SHARING_VIOLATION")]
    public void Run_MatchFileTheSystemCannotOpen_IsAnArgumentError(string name, int windowsError, string expected)
    {
        (int exitCode, string output, string error) = CsvgrepRunner.Run(["-c", "1", "-f", name, "people.csv"], openFile: _ => throw new IOException("The system's text", unchecked((int)0x80070000) | windowsError));

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.EndsWith($"\ncsvgrep: error: argument -f/--file: can't open '{name}': {expected}\n", error);
    }

    [TestMethod]
    public void Run_MatchFileNameHoldingNul_IsAnInvalidValue()
    {
        // open raises ValueError, which FileType leaves to argparse's _get_value: "invalid %(type)s value: %(value)r".
        (int exitCode, _, string error) = CsvgrepRunner.Run(["-c", "1", "-f", "a\0b", "people.csv"], openFile: File.OpenRead);

        Assert.AreEqual(2, exitCode);
        Assert.EndsWith("\ncsvgrep: error: argument -f/--file: invalid FileType('r') value: 'a\\x00b'\n", error);
    }

    [TestMethod]
    public void Run_EmptyMatchFileName_IsAMissingFile()
    {
        (int exitCode, _, string error) = CsvgrepRunner.Run(["-c", "1", "-f", string.Empty, "people.csv"], openFile: File.OpenRead);

        Assert.AreEqual(2, exitCode);
        Assert.EndsWith("argument -f/--file: can't open '': [Errno 2] No such file or directory: ''\n", error);
    }

    [TestMethod]
    public void Run_VeryLongMatchFileName_IsThePlatformsError()
    {
        string name = new('a', 40000);
        string reason = OperatingSystem.IsWindows() ? "[Errno 2] No such file or directory" : $"[Errno {(OperatingSystem.IsMacOS() ? 63 : 36)}] File name too long";

        (int exitCode, _, string error) = CsvgrepRunner.Run(["-c", "1", "-f", name, "people.csv"], openFile: File.OpenRead);

        Assert.AreEqual(2, exitCode);
        Assert.EndsWith($"argument -f/--file: can't open '{name}': {reason}: '{name}'\n", error);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_MatchFileThatIsADirectoryOnWindows_IsAPermissionError() => AssertDirectoryIsReportedAs("[Errno 13] Permission denied");

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_MatchFileThatIsADirectoryOffWindows_IsAnIsADirectoryError() => AssertDirectoryIsReportedAs("[Errno 21] Is a directory");

    private static void AssertDirectoryIsReportedAs(string reason)
    {
        string directory = Directory.CreateTempSubdirectory("csvgrep").FullName;
        try
        {
            (int exitCode, _, string error) = CsvgrepRunner.Run(["-c", "1", "-f", directory, "people.csv"], openFile: File.OpenRead);

            Assert.AreEqual(2, exitCode);
            Assert.EndsWith($"argument -f/--file: can't open '{directory}': {reason}: {PythonStrings.Repr(directory)}\n", error);
        }
        finally
        {
            Directory.Delete(directory);
        }
    }

    [TestMethod]
    public void Run_MatchFileNotUtf8_ReportsTheEncodingHint()
    {
        Dictionary<string, byte[]> files = new() { ["bad.txt"] = [0xFF, 0x0A] };

        (int exitCode, _, string error) = CsvgrepRunner.Run(["-c", "1", "-f", "bad.txt", "people.csv"], files: files);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("Your file is not \"utf-8-sig\" encoded. Please specify the correct encoding with the --encoding flag. Use the -v flag to see the complete error.\n", error);
    }

    [TestMethod]
    public void Run_BadRegex_ReportsPatternErrorAndExitsOne()
    {
        (int exitCode, string output, string error) = CsvgrepRunner.Run(["-c", "1", "-r", "(", "people.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("PatternError: missing ), unterminated subpattern at position 0\n", error);
    }

    [TestMethod]
    public void Run_BadRegexVerbose_ReportsTheQualifiedPatternError()
    {
        (_, _, string error) = CsvgrepRunner.Run(["-v", "-c", "1", "-r", "a**", "people.csv"]);

        Assert.AreEqual("re.PatternError: multiple repeat at position 2\n", error);
    }

    [TestMethod]
    public void Run_UnknownColumn_ReportsColumnIdentifierError()
    {
        (int exitCode, _, string error) = CsvgrepRunner.Run(["-c", "nope", "-m", "x", "people.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.StartsWith("ColumnIdentifierError: ", error);
    }

    [TestMethod]
    public void Run_FromTheProcess_ReadsTheGivenStandardInput()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = CsvgrepTool.Run(["-c", "1", "-m", "2", "-"], new StringReader("a\n1\n2\n"), output, error);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a\n2\n", output.ToString());
    }
}
