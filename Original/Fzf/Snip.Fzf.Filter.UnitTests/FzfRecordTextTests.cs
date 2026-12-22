namespace Snip.Fzf.Filter;

[TestClass]
public sealed class FzfRecordTextTests
{
    /// <summary>Go reads each byte that is not part of valid UTF-8 as one U+FFFD; measured with fzf 0.76.0, whose output shows them.</summary>
    [TestMethod]
    [DataRow("C3A962", "\u00E9b")]
    [DataRow("FF62", "\uFFFDb")]
    [DataRow("78E28262", "x\uFFFD\uFFFDb")]
    [DataRow("EDA080", "\uFFFD\uFFFD\uFFFD")]
    [DataRow("C0AF", "\uFFFD\uFFFD")]
    [DataRow("F09F98", "\uFFFD\uFFFD\uFFFD")]
    [DataRow("F09F9880FF", "\U0001F600\uFFFD")]
    [DataRow("", "")]
    public void Decode_InvalidBytes_AreOneReplacementCharacterEach(string record, string expected) =>
        Assert.AreEqual(expected, FzfRecordText.Decode(Convert.FromHexString(record)));

    [TestMethod]
    [DataRow("FFC3A9F09F9880E28262")]
    [DataRow("EFBFBDFF")]
    [DataRow("616263")]
    public void Edit_NothingRemoved_GivesTheSameBytes(string record) =>
        Assert.AreEqual(record, Convert.ToHexString(FzfRecordText.Edit(Convert.FromHexString(record), static text => text)));

    [TestMethod]
    public void Edit_RemovedText_KeepsTheInvalidBytesAroundIt() =>
        Assert.AreEqual("FFFE", Convert.ToHexString(FzfRecordText.Edit([0xFF, (byte)'a', 0xFE], static text => text.Replace("a", string.Empty, StringComparison.Ordinal))));
}
