namespace Snip.Csvkit.Csvstack.UnitTests;

/// <summary>The buffer csvstack's output is held in.</summary>
[TestClass]
public sealed class PythonBufferedOutputTests
{
    [TestMethod]
    public void Write_UpToTheBuffersSize_IsHeldUntilDisposed()
    {
        using StringWriter output = new();
        using (PythonBufferedOutput buffered = new(output))
        {
            buffered.Write('a');
            buffered.Write("b");
            buffered.Write(['c', 'd'], 0, 2);

            Assert.AreEqual(string.Empty, output.ToString());
            Assert.AreSame(output.Encoding, buffered.Encoding);
        }

        Assert.AreEqual("abcd", output.ToString());
    }

    [TestMethod]
    public void Write_PastTheBuffersSize_IsWrittenOut()
    {
        using StringWriter output = new();
        using PythonBufferedOutput buffered = new(output);

        buffered.Write(new string('x', PythonBufferedOutput.HeldCharacters + 1));

        Assert.HasCount(PythonBufferedOutput.HeldCharacters + 1, output.ToString());
    }
}
