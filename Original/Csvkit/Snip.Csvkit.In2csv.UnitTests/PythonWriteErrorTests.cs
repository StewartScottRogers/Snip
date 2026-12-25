using System.Runtime.InteropServices;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.In2csv.UnitTests;

/// <summary>
/// The numbers and texts of a failed write. Only <c>ENOSPC</c>'s was measured from csvkit's in2csv, on Linux; the others are
/// what the C library and Windows' C runtime define.
/// </summary>
[TestClass]
public sealed class PythonWriteErrorTests
{
    [TestMethod]
    [DataRow(28, "OSError", "[Errno 28] No space left on device", DisplayName = "ENOSPC")]
    [DataRow(unchecked((int)0x80070070), "OSError", "[Errno 28] No space left on device", DisplayName = "ERROR_DISK_FULL")]
    [DataRow(unchecked((int)0x80070021), "PermissionError", "[Errno 13] Permission denied", DisplayName = "ERROR_LOCK_VIOLATION")]
    [DataRow(unchecked((int)0x8007045D), "OSError", "[Errno 22] Invalid argument", DisplayName = "ERROR_IO_DEVICE")]
    public void From_IOException_IsItsErrnoWithoutAPath(int hresult, string typeName, string message)
    {
        PythonException error = PythonWriteError.From(new IOException("no : 'path'", hresult));

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void From_ErrnoWithoutATextOfItsOwn_HasTheSystemsText()
    {
        PythonException error = PythonWriteError.From(new IOException("no", 5));

        Assert.AreEqual("OSError", error.TypeName);
        Assert.AreEqual($"[Errno 5] {Marshal.GetPInvokeErrorMessage(5)}", error.Message);
    }

    [TestMethod]
    public void From_AccessDeniedAsWindowsGivesIt_IsBadFileDescriptor()
    {
        PythonException error = PythonWriteError.From(new UnauthorizedAccessException());

        Assert.AreEqual("OSError", error.TypeName);
        Assert.AreEqual("[Errno 9] Bad file descriptor", error.Message);
    }

    [TestMethod]
    [DataRow(13, "PermissionError")]
    [DataRow(1, "PermissionError")]
    [DataRow(9, "OSError")]
    public void From_AccessDeniedOffWindows_IsTheInnerErrno(int errno, string typeName)
    {
        PythonException error = PythonWriteError.From(new UnauthorizedAccessException("no", new IOException("no", errno)));

        Assert.AreEqual(typeName, error.TypeName);
        Assert.StartsWith($"[Errno {errno}] ", error.Message);
    }

    [TestMethod]
    public void From_FilePastTheSizeLimit_IsFileTooLarge()
    {
        PythonException error = PythonWriteError.From(new ArgumentOutOfRangeException());

        Assert.AreEqual("OSError", error.TypeName);
        Assert.AreEqual("[Errno 27] File too large", error.Message);
    }

    [TestMethod]
    public void IsWriteFailure_AnotherException_IsFalse()
    {
        Assert.IsFalse(PythonWriteError.IsWriteFailure(new InvalidOperationException()));
    }
}
