using System.Buffers.Binary;
using System.Text;

namespace Snip.StandardStreams;

[TestClass]
public sealed class WindowsPipeNameTests
{
    // Each measured: mlr 6.24.0 for Windows writing to a pipe of this name (ADR-0298).
    [TestMethod]
    [DataRow(@"\msys-1888ae32e00d56aa-pty0-to-master", true)]
    [DataRow(@"\cygwin-1888ae32e00d56aa-pty12-to-master", true)]
    [DataRow(@"\msys-1-pty0-from-master", true)]
    [DataRow(@"\msys-1-pty0-to-master-nat", true)]
    [DataRow(@"\msys-1-pty-to-master", true)]
    [DataRow(@"\msys-xyz-ptyabc-to-master", true)]
    [DataRow(@"\Device\NamedPipe\msys-1-pty0-to-master", true)]
    [DataRow(@"\Device\NamedPipe\cygwin-1-pty0-to-master", true)]
    [DataRow(@"\msys--pty0-to-master", false)]
    [DataRow(@"\msys-1-pty0-to", false)]
    [DataRow(@"\msys-1-pty0-to-maste", false)]
    [DataRow(@"\msys-1-pty0-to-masters", false)]
    [DataRow(@"\msys-1-pty0-into-master", false)]
    [DataRow(@"\msys-1-pty0--to-master", false)]
    [DataRow(@"\msys-1-tty0-to-master", false)]
    [DataRow(@"\msys-1-2-pty0-to-master", false)]
    [DataRow(@"\msys2-1-pty0-to-master", false)]
    [DataRow(@"\xmsys-1-pty0-to-master", false)]
    [DataRow(@"\mingw-1-pty0-to-master", false)]
    [DataRow(@"\x\msys-1-pty0-to-master", false)]
    [DataRow(@"\cygwin-1-pty0-to-master\x", false)]
    [DataRow(@"\MSYS-1-pty0-to-master", false)]
    [DataRow(@"\msys-1-PTY0-to-master", false)]
    [DataRow(@"\msys-1-pty0-TO-master", false)]
    [DataRow(@"\msys-1-pty0-to-Master", false)]
    [DataRow(@"\msys 1 pty0 to master", false)]
    [DataRow(@"\plain", false)]
    public void IsMsysTerminal_NameOfAPipe_AnswersAsMlr(string name, bool expected)
    {
        Assert.AreEqual(expected, WindowsPipeName.IsMsysTerminal(name));
    }

    // Not measured: the system gives no pipe a name without its backslash.
    [TestMethod]
    [DataRow("")]
    [DataRow("msys-1-pty0-to-master")]
    public void IsMsysTerminal_NoBackslash_IsFalse(string name)
    {
        Assert.IsFalse(WindowsPipeName.IsMsysTerminal(name));
    }

    [TestMethod]
    [DataRow(0u, "")]
    [DataRow(4u, @"\a")]
    [DataRow(6u, @"\ab")]
    [DataRow(5u, null, DisplayName = "an odd length")]
    [DataRow(8u, null, DisplayName = "one character more than is there")]
    [DataRow(0x80000000u, null, DisplayName = "negative as a signed number")]
    [DataRow(uint.MaxValue, null)]
    public void Read_LengthBeforeTextWithNoTerminator_TakesOnlyThatMuch(uint length, string? expected)
    {
        byte[] information = [0, 0, 0, 0, .. Encoding.Unicode.GetBytes(@"\ab")];
        BinaryPrimitives.WriteUInt32LittleEndian(information, length);

        Assert.AreEqual(expected, WindowsPipeName.Read(information));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(3)]
    public void Read_TooShortForALength_IsNull(int size)
    {
        Assert.IsNull(WindowsPipeName.Read(new byte[size]));
    }
}
