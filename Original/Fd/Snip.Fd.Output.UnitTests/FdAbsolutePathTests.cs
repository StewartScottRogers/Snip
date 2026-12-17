namespace Snip.Fd.Output;

/// <summary>
/// fd 10.5.2 with -a printed &lt;current directory&gt;\src\sub\ for the search path src/ and
/// &lt;current directory&gt;\src\main.rs for ./src and src/../src (measured on 2026-12-16, Windows).
/// </summary>
[TestClass]
public sealed class FdAbsolutePathTests
{
    [TestMethod]
    [DataRow("C:\\Temp\\fx", "src/", '\\', "C:\\Temp\\fx\\src")]
    [DataRow("C:\\Temp\\fx", "./src", '\\', "C:\\Temp\\fx\\src")]
    [DataRow("C:\\Temp\\fx", "src/../src", '\\', "C:\\Temp\\fx\\src")]
    [DataRow("C:\\Temp\\fx", ".", '\\', "C:\\Temp\\fx")]
    [DataRow("C:\\Temp\\fx", "D:\\data", '\\', "D:\\data")]
    [DataRow("C:\\Temp\\fx", "D:/data/", '\\', "D:\\data")]
    [DataRow("C:\\Temp\\fx", "C:", '\\', "C:\\Temp\\fx\\C:")]
    [DataRow("C:\\Temp\\fx", "C:x", '\\', "C:\\Temp\\fx\\C:x")]
    [DataRow("/home/me/fx", "src/sub", '/', "/home/me/fx/src/sub")]
    [DataRow("/home/me/fx", "/abs/x", '/', "/abs/x")]
    [DataRow("/home/me/fx", "", '/', "/home/me/fx")]
    [DataRow("/", "../x", '/', "/x")]
    [DataRow("rel", "x", '/', "rel/x")]
    public void Resolve_SearchPath_GivesNormalisedAbsolutePath(string currentDirectory, string searchPath, char nativeSeparator, string expected)
    {
        string resolved = FdAbsolutePath.Resolve(currentDirectory, searchPath, nativeSeparator);

        Assert.AreEqual(expected, resolved);
    }
}
