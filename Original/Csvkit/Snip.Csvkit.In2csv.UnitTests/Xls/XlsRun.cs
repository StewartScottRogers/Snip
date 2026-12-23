namespace Snip.Csvkit.In2csv.UnitTests.Xls;

/// <summary>
/// Runs in2csv on one xls file held in memory, and checks all it writes. Every expected text was measured from csvkit
/// 2.2.0's own in2csv on the same bytes (agate-excel 0.4.3 over xlrd 2.0.2), but where a test says snip differs.
/// </summary>
internal static class XlsRun
{
    /// <summary>Checks that in2csv exits 0 and writes only the text expected.</summary>
    internal static void Writes(string expectedOutput, byte[] file, params string[] options)
    {
        (int exitCode, string output, string error) = Run(file, options);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(0, exitCode);
    }

    /// <summary>Checks that in2csv exits 1 with the line expected on standard error, after what xlrd printed.</summary>
    internal static void Fails(string expectedError, byte[] file, string expectedOutput = "", params string[] options)
    {
        (int exitCode, string output, string error) = Run(file, options);

        Assert.AreEqual(expectedError + "\n", error);
        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(1, exitCode);
    }

    private static (int ExitCode, string Output, string Error) Run(byte[] file, string[] options) =>
        In2csvRunner.Run([.. options, "x.xls"], TextReader.Null, new Dictionary<string, byte[]> { ["x.xls"] = file }, out _);
}
