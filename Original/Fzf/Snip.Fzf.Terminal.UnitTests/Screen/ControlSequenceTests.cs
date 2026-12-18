using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Terminal.UnitTests.Screen;

[TestClass]
public sealed class ControlSequenceTests
{
    [TestMethod]
    public void Parse_PrivateMode_SplitsPrefixParametersAndFinal()
    {
        ControlSequence? sequence = ControlSequence.Parse("?1049", 'h');

        Assert.IsNotNull(sequence);
        Assert.AreEqual('?', sequence.Prefix);
        Assert.AreEqual(1049, sequence.Parameters.Single());
        Assert.AreEqual(string.Empty, sequence.Intermediates);
        Assert.AreEqual('h', sequence.Final);
    }

    [TestMethod]
    public void Parse_OmittedParameters_AreZero()
    {
        ControlSequence? sequence = ControlSequence.Parse(";1;", 'm');

        Assert.IsNotNull(sequence);
        Assert.AreEqual('\0', sequence.Prefix);
        CollectionAssert.AreEqual(new[] { 0, 1, 0 }, sequence.Parameters.ToArray());
    }

    [TestMethod]
    public void Parse_NoParameters_IsEmpty()
    {
        ControlSequence? sequence = ControlSequence.Parse(string.Empty, 'm');

        Assert.IsNotNull(sequence);
        Assert.IsEmpty(sequence.Parameters);
    }

    [TestMethod]
    public void Parse_Intermediates_AreKept()
    {
        ControlSequence? sequence = ControlSequence.Parse("?2004$", 'p');

        Assert.IsNotNull(sequence);
        Assert.AreEqual("$", sequence.Intermediates);
        Assert.AreEqual(2004, sequence.Parameters[0]);
    }

    [TestMethod]
    public void Parse_HugeParameter_IsHeldAtTheMaximum()
    {
        ControlSequence? sequence = ControlSequence.Parse("99999999999999", 'C');

        Assert.IsNotNull(sequence);
        Assert.AreEqual(ControlSequence.MaximumParameter, sequence.Parameters[0]);
    }

    [TestMethod]
    [DataRow("38:2:1:2:3")]
    [DataRow("1?")]
    [DataRow("1$2")]
    public void Parse_Malformed_IsNull(string body)
    {
        Assert.IsNull(ControlSequence.Parse(body, 'm'));
    }

    [TestMethod]
    public void ParameterOr_MissingOrZero_GivesTheFallback()
    {
        ControlSequence sequence = ControlSequence.Parse("0;7", 'H')!;

        Assert.AreEqual(4, sequence.ParameterOr(0, 4));
        Assert.AreEqual(7, sequence.ParameterOr(1, 4));
        Assert.AreEqual(4, sequence.ParameterOr(2, 4));
    }
}
