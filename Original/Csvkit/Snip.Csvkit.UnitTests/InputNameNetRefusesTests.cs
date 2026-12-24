using Snip.Command.Abstractions;

namespace Snip.Csvkit;

/// <summary>
/// An input file name .NET refuses with <see cref="ArgumentException"/>: one holding NUL, which only a caller of the .NET API or
/// the MCP server can give, and on Windows a blank one. Every tool ends as csvkit does, with Python's error (ADR-0300).
/// </summary>
[TestClass]
public sealed class InputNameNetRefusesTests
{
    private const string Name = "NAME";

    [TestMethod]
    [DataRow("csvclean", "-a", Name)]
    [DataRow("csvcut", Name)]
    [DataRow("csvformat", Name)]
    [DataRow("csvgrep", "-c", "1", "-m", "x", Name)]
    [DataRow("csvjoin", Name, Name)]
    [DataRow("csvjson", Name)]
    [DataRow("csvjson", "--stream", "--no-inference", "--snifflimit", "0", Name)]
    [DataRow("csvlook", Name)]
    [DataRow("csvpy", Name)]
    [DataRow("csvsort", Name)]
    [DataRow("csvsql", Name)]
    [DataRow("csvstack", Name, Name)]
    [DataRow("csvstack", "--filenames", Name, Name)]
    [DataRow("csvstat", Name)]
    [DataRow("csvstat", "--count", Name)]
    [DataRow("in2csv", "-f", "csv", Name)]
    [DataRow("in2csv", "-f", "json", Name)]
    [DataRow("in2csv", "-f", "fixed", "-s", Name, Name)]
    [DataRow("in2csv", "-f", "xls", Name)]
    [DataRow("in2csv", "-f", "xlsx", Name)]
    [DataRow("in2csv", "-n", "-f", "xlsx", Name)]
    [DataRow("in2csv", "-f", "dbf", Name)]
    [DataRow("sql2csv", Name)]
    public void Run_BlankOrNulHoldingInputName_ReportsPythonsErrorAndExits1(params string[] arguments)
    {
        AssertFails(arguments, " ", "FileNotFoundError: [Errno 2] No such file or directory: ' '\n");
        AssertFails(arguments, "a\0b", OperatingSystem.IsWindows() ? "ValueError: embedded null character\n" : "ValueError: embedded null byte\n");
    }

    private static void AssertFails(string[] arguments, string name, string expectedError)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        string[] named = [.. arguments.Select(argument => argument == Name ? name : argument)];

        int exitCode = new CsvkitCommand().Run(new SnipInvocation(named, TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(expectedError, error.ToString());
        Assert.AreEqual(1, exitCode);
    }
}
