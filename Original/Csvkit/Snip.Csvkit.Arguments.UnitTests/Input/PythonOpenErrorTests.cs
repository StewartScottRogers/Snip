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
        PythonException error = PythonOpenError.From(WindowsError(code), "q*.csv", isWindows: true, isMacOS: false);

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void From_ErrnoOffWindows_KeepsTheErrnoAndTheSystemsText()
    {
        PythonException error = PythonOpenError.From(new IOException("loop", 40), "loop", isWindows: false, isMacOS: false);

        Assert.AreEqual("OSError", error.TypeName);
        Assert.AreEqual($"[Errno 40] {Marshal.GetPInvokeErrorMessage(40)}: 'loop'", error.Message);
    }

    [TestMethod]
    [DataRow(1, "PermissionError", "Operation not permitted")]
    [DataRow(2, "FileNotFoundError", "No such file or directory")]
    [DataRow(13, "PermissionError", "Permission denied")]
    [DataRow(20, "NotADirectoryError", "Not a directory")]
    [DataRow(21, "IsADirectoryError", "Is a directory")]
    public void From_ErrnoWithASubclassOfItsOwnOffWindows_IsThatSubclass(int errno, string typeName, string text)
    {
        PythonException error = PythonOpenError.From(new IOException("refused", errno), "x/../a.csv", isWindows: false, isMacOS: false);

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual($"[Errno {errno}] {text}: 'x/../a.csv'", error.Message);
    }

    /// <summary>The <c>errno</c> decides, not .NET's look at the path, which it would shorten first.</summary>
    [TestMethod]
    public void From_DeniedAccessWithTheErrnoOfADirectoryOffWindows_IsIsADirectoryError()
    {
        PythonException error = PythonOpenError.From(new UnauthorizedAccessException("denied", new IOException("directory", 21)), "link/../missing", isWindows: false, isMacOS: false);

        Assert.AreEqual("IsADirectoryError", error.TypeName);
        Assert.AreEqual("[Errno 21] Is a directory: 'link/../missing'", error.Message);
    }

    [TestMethod]
    public void From_OperationNotPermitted_IsPermissionErrorWithErrno1()
    {
        PythonException error = PythonOpenError.From(new UnauthorizedAccessException("denied", new IOException("not permitted", 1)), "missing.csv", isWindows: false, isMacOS: true);

        Assert.AreEqual("PermissionError", error.TypeName);
        Assert.AreEqual("[Errno 1] Operation not permitted: 'missing.csv'", error.Message);
    }

    [TestMethod]
    [DataRow(true, false, "FileNotFoundError", "[Errno 2] No such file or directory: 'long'")]
    [DataRow(false, false, "OSError", "[Errno 36] File name too long: 'long'")]
    [DataRow(false, true, "OSError", "[Errno 63] File name too long: 'long'")]
    public void From_PathTooLong_IsThePlatformsError(bool isWindows, bool isMacOS, string typeName, string message)
    {
        PythonException error = PythonOpenError.From(new PathTooLongException(), "long", isWindows, isMacOS);

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void Translates_Exception_IsWhetherNetThrowsItForAFile()
    {
        Assert.IsTrue(PythonOpenError.Translates(new FileNotFoundException()));
        Assert.IsTrue(PythonOpenError.Translates(new UnauthorizedAccessException()));
        Assert.IsTrue(PythonOpenError.Translates(new ArgumentException("The path is empty.")));
        Assert.IsFalse(PythonOpenError.Translates(new InvalidOperationException()));
    }

    [TestMethod]
    [DataRow("", true, "FileNotFoundError", "[Errno 2] No such file or directory: ''")]
    [DataRow(" ", true, "FileNotFoundError", "[Errno 2] No such file or directory: ' '")]
    [DataRow("a\0b", true, "ValueError", "embedded null character")]
    [DataRow("", false, "FileNotFoundError", "[Errno 2] No such file or directory: ''")]
    [DataRow("a\0b", false, "ValueError", "embedded null byte")]
    public void From_NameNetRefuses_IsCPythonsError(string path, bool isWindows, string typeName, string message)
    {
        PythonException error = PythonOpenError.From(new ArgumentException("The path is empty."), path, isWindows, isMacOS: false);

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

    [TestMethod]
    [DataRow("", false, DisplayName = "The name alone")]
    [DataRow("/", true, DisplayName = "A trailing slash, which .NET reports as a missing directory")]
    [DataRow("/.", false, DisplayName = "The directory's own entry")]
    public void From_DirectoryOnWindows_IsPermissionError(string ending, bool isReportedMissing)
    {
        PythonException error = FromDirectory(ending, isReportedMissing, isWindows: true);

        Assert.AreEqual("PermissionError", error.TypeName);
        StringAssert.StartsWith(error.Message, "[Errno 13] Permission denied: '", StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow(true, DisplayName = "A directory, which .NET reports as missing")]
    [DataRow(false, DisplayName = "A drive's root, which .NET reports as denied")]
    public void From_DirectoryEndingInABackslashOnWindows_IsFileNotFoundError(bool isReportedMissing)
    {
        PythonException error = FromDirectory("\\", isReportedMissing, isWindows: true);

        Assert.AreEqual("FileNotFoundError", error.TypeName);
        StringAssert.StartsWith(error.Message, "[Errno 2] No such file or directory: '", StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow("", DisplayName = "The name alone")]
    [DataRow("/", DisplayName = "A trailing slash")]
    [DataRow("/.", DisplayName = "The directory's own entry")]
    public void From_DirectoryOffWindows_IsIsADirectoryError(string ending)
    {
        PythonException error = FromDirectory(ending, isReportedMissing: false, isWindows: false);

        Assert.AreEqual("IsADirectoryError", error.TypeName);
        StringAssert.StartsWith(error.Message, "[Errno 21] Is a directory: '", StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void From_MissingDirectory_IsFileNotFoundError(bool isWindows)
    {
        PythonException error = PythonOpenError.From(new DirectoryNotFoundException(), "no-such-directory/a.csv", isWindows, isMacOS: false);

        Assert.AreEqual("FileNotFoundError", error.TypeName);
        Assert.AreEqual("[Errno 2] No such file or directory: 'no-such-directory/a.csv'", error.Message);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void From_FileThatAccessRightsDeny_IsPermissionError(bool isWindows)
    {
        PythonException error = PythonOpenError.From(new UnauthorizedAccessException(), "denied.csv", isWindows, isMacOS: false);

        Assert.AreEqual("PermissionError", error.TypeName);
        Assert.AreEqual("[Errno 13] Permission denied: 'denied.csv'", error.Message);
    }

    [TestMethod]
    [DataRow("no-such-drive:", "'no-such-drive:'")]
    [DataRow("no-such-drive:/", "'no-such-drive:/'")]
    [DataRow("no-such-drive:\\", @"'no-such-drive:\\'")]
    public void From_RootOfAMissingDriveOnWindows_IsFileNotFoundError(string path, string repr)
    {
        // .NET throws UnauthorizedAccessException for the root of a drive that does not exist.
        PythonException error = PythonOpenError.From(new UnauthorizedAccessException(), path, isWindows: true, isMacOS: false);

        Assert.AreEqual("FileNotFoundError", error.TypeName);
        Assert.AreEqual($"[Errno 2] No such file or directory: {repr}", error.Message);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(".", "PermissionError", "[Errno 13] Permission denied: '.'")]
    [DataRow("./", "PermissionError", "[Errno 13] Permission denied: './'")]
    [DataRow(@".\", "FileNotFoundError", @"[Errno 2] No such file or directory: '.\\'")]
    [DataRow("/", "PermissionError", "[Errno 13] Permission denied: '/'")]
    [DataRow(@"\", "FileNotFoundError", @"[Errno 2] No such file or directory: '\\'")]
    public void From_DirectoryOpenedOnWindows_IsTheErrorOfTheCRuntime(string path, string typeName, string message)
    {
        PythonException error = Open(path);

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow(".")]
    [DataRow("./")]
    [DataRow("/")]
    public void From_DirectoryOpenedOffWindows_IsIsADirectoryError(string path)
    {
        PythonException error = Open(path);

        Assert.AreEqual("IsADirectoryError", error.TypeName);
        Assert.AreEqual($"[Errno 21] Is a directory: '{path}'", error.Message);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("/")]
    [DataRow("\\")]
    public void From_FileNameEndingInASeparatorOpenedOnWindows_IsInvalidArgument(string separator)
    {
        string directory = Directory.CreateTempSubdirectory("snip-csvkit-open-").FullName;
        try
        {
            string path = Path.Join(directory, "a.csv");
            File.WriteAllText(path, "a\n");

            PythonException error = Open(path + separator);

            Assert.AreEqual("OSError", error.TypeName);
            StringAssert.StartsWith(error.Message, "[Errno 22] Invalid argument: '", StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Translates .NET's error for a new directory whose name is followed by <paramref name="ending"/>.</summary>
    private static PythonException FromDirectory(string ending, bool isReportedMissing, bool isWindows)
    {
        string directory = Directory.CreateTempSubdirectory("snip-csvkit-open-").FullName;
        try
        {
            Exception error = isReportedMissing ? new DirectoryNotFoundException() : new UnauthorizedAccessException();
            return PythonOpenError.From(error, directory + ending, isWindows, isMacOS: false);
        }
        finally
        {
            Directory.Delete(directory);
        }
    }

    /// <summary>Opens <paramref name="name"/> in a new, empty directory and returns the translated error.</summary>
    private static PythonException OpenMissing(string name)
    {
        string directory = Directory.CreateTempSubdirectory("snip-csvkit-open-").FullName;
        try
        {
            return Open(Path.Join(directory, name));
        }
        finally
        {
            Directory.Delete(directory);
        }
    }

    private static PythonException Open(string path)
    {
        CsvkitInputFile file = CsvkitInputFile.Open(path, "utf-8", TextReader.Null, File.OpenRead);
        return Assert.ThrowsExactly<PythonException>(() => file.Lines.ToArray());
    }

    private static IOException WindowsError(int code) => new("The system's text", unchecked((int)0x80070000) | code);
}
