using System.Runtime.InteropServices;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Arguments.UnitTests.Input;

/// <summary>
/// The <c>OSError</c> of CPython 3.14.11's <c>open</c>. The Windows <c>errno</c> values were measured by opening
/// such names with the C runtime's <c>_wopen</c>, which <c>Modules/_io/fileio.c</c> line 413 calls, and read from
/// <c>PC/errmap.h</c> lines 25-141 for the codes no local file gives.
/// </summary>
[TestClass]
public sealed class PythonOpenErrorTests
{
    private const int LinuxNameTooLong = 36;

    [TestMethod]
    [DataRow(123, "OSError", "[Errno 22] Invalid argument: 'q*.csv'", DisplayName = "ERROR_INVALID_NAME")]
    [DataRow(267, "OSError", "[Errno 22] Invalid argument: 'q*.csv'", DisplayName = "ERROR_DIRECTORY, a file's name ending in a slash")]
    [DataRow(32, "PermissionError", "[Errno 13] Permission denied: 'q*.csv'", DisplayName = "ERROR_SHARING_VIOLATION")]
    [DataRow(33, "PermissionError", "[Errno 13] Permission denied: 'q*.csv'", DisplayName = "ERROR_LOCK_VIOLATION")]
    [DataRow(21, "PermissionError", "[Errno 13] Permission denied: 'q*.csv'", DisplayName = "ERROR_NOT_READY")]
    [DataRow(53, "FileNotFoundError", "[Errno 2] No such file or directory: 'q*.csv'", DisplayName = "ERROR_BAD_NETPATH")]
    [DataRow(4, "OSError", "[Errno 24] Too many open files: 'q*.csv'", DisplayName = "ERROR_TOO_MANY_OPEN_FILES")]
    public void From_WindowsErrorCode_IsTheErrnoOfTheCRuntime(int code, string typeName, string message)
    {
        PythonException error = PythonOpenError.From(WindowsError(code), "q*.csv", LinuxNameTooLong);

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void From_ErrnoOffWindows_KeepsTheErrnoAndTheSystemsText()
    {
        PythonException error = PythonOpenError.From(new IOException("loop", 40), "loop", LinuxNameTooLong);

        Assert.AreEqual("OSError", error.TypeName);
        Assert.AreEqual($"[Errno 40] {Marshal.GetPInvokeErrorMessage(40)}: 'loop'", error.Message);
    }

    [TestMethod]
    public void From_OperationNotPermitted_IsPermissionErrorWithErrno1()
    {
        PythonException error = PythonOpenError.From(new UnauthorizedAccessException("denied", new IOException("not permitted", 1)), "missing.csv", LinuxNameTooLong);

        Assert.AreEqual("PermissionError", error.TypeName);
        Assert.AreEqual("[Errno 1] Operation not permitted: 'missing.csv'", error.Message);
    }

    [TestMethod]
    [DataRow(true, false, "FileNotFoundError", "[Errno 2] No such file or directory: 'long'")]
    [DataRow(false, false, "OSError", "[Errno 36] File name too long: 'long'")]
    [DataRow(false, true, "OSError", "[Errno 63] File name too long: 'long'")]
    public void From_PathTooLong_IsThePlatformsError(bool isWindows, bool isMacOS, string typeName, string message)
    {
        PythonException error = PythonOpenError.From(new PathTooLongException(), "long", PythonOpenError.NameTooLongErrno(isWindows, isMacOS));

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void From_WildcardNameOpenedOnWindows_IsInvalidArgument()
    {
        PythonException error = OpenMissing("q*.csv");

        Assert.AreEqual("OSError", error.TypeName);
        StringAssert.StartsWith(error.Message, "[Errno 22] Invalid argument: '", StringComparison.Ordinal);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void From_WildcardNameOpenedOffWindows_IsFileNotFound()
    {
        PythonException error = OpenMissing("q*.csv");

        Assert.AreEqual("FileNotFoundError", error.TypeName);
        StringAssert.StartsWith(error.Message, "[Errno 2] No such file or directory: '", StringComparison.Ordinal);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void From_NameOverTheLimitOpenedOffWindows_IsFileNameTooLong()
    {
        PythonException error = OpenMissing(new string('a', 300));

        Assert.AreEqual("OSError", error.TypeName);
        StringAssert.StartsWith(error.Message, OperatingSystem.IsMacOS() ? "[Errno 63] File name too long: '" : "[Errno 36] File name too long: '", StringComparison.Ordinal);
    }

    /// <summary>Opens <paramref name="name"/> in a new, empty directory and returns the translated error.</summary>
    private static PythonException OpenMissing(string name)
    {
        string directory = Directory.CreateTempSubdirectory("snip-csvkit-open-").FullName;
        try
        {
            string path = Path.Join(directory, name);
            CsvkitInputFile file = CsvkitInputFile.Open(path, "utf-8", TextReader.Null, File.OpenRead);
            return Assert.ThrowsExactly<PythonException>(() => file.Lines.ToArray());
        }
        finally
        {
            Directory.Delete(directory);
        }
    }

    private static IOException WindowsError(int code) => new("The system's text", unchecked((int)0x80070000) | code);
}
