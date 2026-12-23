namespace Snip.Miller.Formats.Yaml.Input;

[TestClass]
public sealed class YamlKeyOrderTests
{
    [TestMethod]
    public void CompareTexts_SupplementaryAndPrivateUse_ComparesUtf8Bytes() =>
        Assert.IsGreaterThan(0, YamlKeyOrder.CompareTexts("\U0001F600", "\uE000"));

    [TestMethod]
    public void Compare_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => YamlKeyOrder.Instance.Compare(null, YamlScalarValue.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => YamlKeyOrder.Instance.Compare(YamlScalarValue.Null, null));
    }
}
