namespace Snip.Miller.Dsl.Functions;

[TestClass]
public sealed class MillerFunctionContextTests
{
    [TestMethod]
    public void Constructor_Seams_ExposesEachSeam()
    {
        FakeTimeZoneLookup timeZones = new();
        FakeSystemRunner systemRunner = new();
        FakeFileStatusReader fileStatusReader = new();

        MillerFunctionContext context = new(TimeProvider.System, timeZones, systemRunner, fileStatusReader);

        Assert.AreSame(TimeProvider.System, context.TimeProvider);
        Assert.AreSame(timeZones, context.TimeZones);
        Assert.AreSame(systemRunner, context.SystemRunner);
        Assert.AreSame(fileStatusReader, context.FileStatusReader);
        Assert.IsNull(context.TzEnvironmentValue);
    }

    [TestMethod]
    public void TzEnvironmentValue_Set_ReadsBack()
    {
        MillerFunctionContext context = CreateContext();

        context.TzEnvironmentValue = "Asia/Tokyo";

        Assert.AreEqual("Asia/Tokyo", context.TzEnvironmentValue);
    }

    [TestMethod]
    public void RandomSource_Default_IsAMillerRandomSource()
    {
        MillerFunctionContext context = CreateContext();

        Assert.IsInstanceOfType<MillerRandomSource>(context.RandomSource);
    }

    [TestMethod]
    public void RandomSource_Set_ReadsBack()
    {
        MillerFunctionContext context = CreateContext();
        MillerRandomSource source = new(new Random(1));

        context.RandomSource = source;

        Assert.AreSame(source, context.RandomSource);
    }

    [TestMethod]
    public void RandomSource_SetNull_Throws()
    {
        MillerFunctionContext context = CreateContext();

        Assert.ThrowsExactly<ArgumentNullException>(() => context.RandomSource = null!);
    }

    [TestMethod]
    public void StandardOutput_Set_ReadsBack()
    {
        MillerFunctionContext context = CreateContext();
        using StringWriter output = new();

        Assert.AreSame(TextWriter.Null, context.StandardOutput);
        context.StandardOutput = output;

        Assert.AreSame(output, context.StandardOutput);
        Assert.ThrowsExactly<ArgumentNullException>(() => context.StandardOutput = null!);
    }

    [TestMethod]
    public void Seams_ThroughFakes_AnswerWithoutTheRealSystem()
    {
        MillerFunctionContext context = CreateContext();
        MillerProgramRequest request = new("echo", ["a", "b"], ["X=1"], "/tmp", "input", CombineOutput: true);

        Assert.AreEqual(TimeZoneInfo.Utc, context.TimeZones.FindTimeZone("UTC"));
        Assert.IsNull(context.TimeZones.FindTimeZone("Asia/Tokyo"));
        Assert.AreEqual("fakehost", context.SystemRunner.HostName);
        Assert.AreEqual("fakeos", context.SystemRunner.OperatingSystemName);
        Assert.AreEqual("shell: echo hi", context.SystemRunner.RunShellCommand("echo hi"));
        Assert.AreEqual("program: echo a b", context.SystemRunner.RunProgram(request));
        Assert.AreSequenceEqual(["X=1"], request.Environment!);
        Assert.AreEqual("/tmp", request.WorkingDirectory);
        Assert.AreEqual("input", request.StandardInput);
        Assert.IsTrue(request.CombineOutput);
        Assert.AreSame(FakeFileStatusReader.Known, context.FileStatusReader.ReadStatus("known.txt"));
        Assert.IsNull(context.FileStatusReader.ReadStatus("missing.txt"));
    }

    [TestMethod]
    public void FileStatus_Fields_ReadBack()
    {
        MillerFileStatus status = new("dir", 0, 493, 1, IsDirectory: true);

        Assert.AreEqual("dir", status.Name);
        Assert.AreEqual(0L, status.Size);
        Assert.AreEqual(493, status.Mode);
        Assert.AreEqual(1L, status.ModifiedEpochSeconds);
        Assert.IsTrue(status.IsDirectory);
    }

    [TestMethod]
    public void Constructor_NullSeam_Throws()
    {
        FakeTimeZoneLookup timeZones = new();
        FakeSystemRunner systemRunner = new();
        FakeFileStatusReader fileStatusReader = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => new MillerFunctionContext(null!, timeZones, systemRunner, fileStatusReader));
        Assert.ThrowsExactly<ArgumentNullException>(() => new MillerFunctionContext(TimeProvider.System, null!, systemRunner, fileStatusReader));
        Assert.ThrowsExactly<ArgumentNullException>(() => new MillerFunctionContext(TimeProvider.System, timeZones, null!, fileStatusReader));
        Assert.ThrowsExactly<ArgumentNullException>(() => new MillerFunctionContext(TimeProvider.System, timeZones, systemRunner, null!));
    }

    internal static MillerFunctionContext CreateContext() =>
        new(TimeProvider.System, new FakeTimeZoneLookup(), new FakeSystemRunner(), new FakeFileStatusReader());
}
