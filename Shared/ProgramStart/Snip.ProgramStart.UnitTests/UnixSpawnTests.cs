using System.Text;
using Snip.SideEffects;

namespace Snip.ProgramStart;

[TestClass]
public sealed class UnixSpawnTests
{
    [TestMethod]
    public void Start_WhereProgramsAreRefused_ThrowsBeforeItReachesTheCLibrary()
    {
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();
        UnixSpawnRequest request = new("/bin/touch", ["touch", "made"], []);

        Assert.ThrowsExactly<SideEffectRefusedException>(() => UnixSpawn.Start(request, out _));

        Assert.AreEqual("running '/bin/touch' is not allowed here", scope.FirstRefusal);
    }

    [TestMethod]
    public void Of_GivesThePathAndTheNameApart_EachWithANulAtTheEnd()
    {
        UnixSpawnTexts texts = UnixSpawnTexts.Of(new UnixSpawnRequest("/opt/a tool", ["tool", "x\"y; z"], ["A=1"]) { WorkingDirectory = "/w" })!;

        Assert.AreEqual("/opt/a tool\0", Encoding.UTF8.GetString(texts.Path));
        CollectionAssert.AreEqual(new[] { "tool\0", "x\"y; z\0" }, texts.Arguments.Select(Encoding.UTF8.GetString).ToArray());
        Assert.AreEqual("A=1\0", Encoding.UTF8.GetString(texts.Environment.Single()));
        Assert.AreEqual("/w\0", Encoding.UTF8.GetString(texts.WorkingDirectory!));
    }

    [TestMethod]
    public void Of_GivesAByteThatIsNotUtf8AsItWas()
    {
        UnixSpawnTexts texts = UnixSpawnTexts.Of(new UnixSpawnRequest("/bin/cat", ["cat", "a\udcff"], []))!;

        CollectionAssert.AreEqual(new byte[] { (byte)'a', 0xFF, 0 }, texts.Arguments[1]);
        Assert.IsNull(texts.WorkingDirectory);
    }

    [TestMethod]
    [DataRow("/bin/a\0b", "name", "A=1", "/w")]
    [DataRow("/bin/a", "na\0me", "A=1", "/w")]
    [DataRow("/bin/a", "name", "A=\0", "/w")]
    [DataRow("/bin/a", "name", "A=1", "/w\0")]
    public void Of_GivesNoTexts_WhenOneHoldsANul(string path, string argument, string variable, string directory) =>
        Assert.IsNull(UnixSpawnTexts.Of(new UnixSpawnRequest(path, [argument], [variable]) { WorkingDirectory = directory }));
}
