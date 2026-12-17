namespace Snip.Miller.Dsl.Functions.SystemFunctions;

/// <summary>
/// Expected values measured with <c>mlr -n put 'end{print stat(...)}'</c> on the pinned mlr 6.24.0:
/// a file's <c>mode</c> prints <c>0666</c> and a directory's <c>020000000777</c> (2147484159 as a number).
/// </summary>
[TestClass]
public sealed class StatFunctionTests
{
    [TestMethod]
    public void Stat_File_GivesNameSizeModeModtimeAndIsdirInOrder()
    {
        SystemCalls calls = new();
        calls.FileStatusReader.Status = new MillerFileStatus("Snip.slnx", 20263, 438, 1797521353, false);

        MillerMap map = calls.Call("stat", MillerValue.FromString("Snip.slnx")).MapValue;

        Assert.AreEqual("Snip.slnx", calls.FileStatusReader.LastPath);
        CollectionAssert.AreEqual(new[] { "name", "size", "mode", "modtime", "isdir" }, map.Names.ToArray());
        Assert.AreEqual("Snip.slnx", map.Get("name").OutputText);
        Assert.AreEqual(20263L, map.Get("size").IntValue);
        Assert.AreEqual(438L, map.Get("mode").IntValue);
        Assert.AreEqual("0666", map.Get("mode").OutputText);
        Assert.AreEqual(1797521353L, map.Get("modtime").IntValue);
        Assert.AreSame(MillerValue.False, map.Get("isdir"));
    }

    [TestMethod]
    public void Stat_Directory_SetsGosDirectoryModeBit()
    {
        SystemCalls calls = new();
        calls.FileStatusReader.Status = new MillerFileStatus(".", 8192, 511, 1797521353, true);

        MillerMap map = calls.Call("stat", MillerValue.FromString(".")).MapValue;

        Assert.AreEqual(2147484159L, map.Get("mode").IntValue);
        Assert.AreEqual("020000000777", map.Get("mode").OutputText);
        Assert.AreSame(MillerValue.True, map.Get("isdir"));
    }

    [TestMethod]
    public void Stat_PathCannotBeRead_GivesError()
    {
        SystemCalls calls = new();

        Assert.AreSame(MillerValue.Error, calls.Call("stat", MillerValue.Empty));
        Assert.AreEqual(string.Empty, calls.FileStatusReader.LastPath);
    }

    [TestMethod]
    public void Stat_NotAString_GivesErrorWithoutReading()
    {
        SystemCalls calls = new();
        calls.FileStatusReader.Status = new MillerFileStatus("x", 0, 0, 0, false);
        MillerValue[] notStrings = [MillerValue.Absent, MillerValue.Error, MillerValue.FromInt(1), MillerValue.FromMap(new MillerMap())];

        foreach (MillerValue value in notStrings)
        {
            Assert.AreSame(MillerValue.Error, calls.Call("stat", value), value.TypeName);
        }

        Assert.IsNull(calls.FileStatusReader.LastPath);
    }
}
