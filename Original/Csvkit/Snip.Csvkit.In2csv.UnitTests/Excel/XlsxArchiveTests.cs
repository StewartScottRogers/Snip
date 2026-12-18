using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.In2csv.Excel;

namespace Snip.Csvkit.In2csv.UnitTests.Excel;

/// <summary>Python's <c>zipfile.ZipFile</c> as openpyxl reads a package.</summary>
[TestClass]
public sealed class XlsxArchiveTests
{
    [TestMethod]
    public void Open_NotAZip_RaisesBadZipFile()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => XlsxArchive.Open([]));

        Assert.AreEqual("zipfile.BadZipFile", error.TypeName);
        Assert.AreEqual("File is not a zip file", error.Message);
    }

    [TestMethod]
    public void Read_MissingEntry_RaisesKeyError()
    {
        XlsxArchive archive = XlsxArchive.Open(XlsxFixture.Zip(new Dictionary<string, string> { ["a.xml"] = "<a/>" }));

        PythonException error = Assert.ThrowsExactly<PythonException>(() => archive.Read("b.xml"));

        Assert.IsTrue(archive.Contains("a.xml"));
        Assert.AreEqual("KeyError", error.TypeName);
        Assert.AreEqual("\"There is no item named 'b.xml' in the archive\"", error.Message);
    }
}
