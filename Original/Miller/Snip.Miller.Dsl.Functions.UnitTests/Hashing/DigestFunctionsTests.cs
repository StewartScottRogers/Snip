namespace Snip.Miller.Dsl.Functions.HashingFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class DigestFunctionsTests
{
    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    [TestMethod]
    [DataRow("md5", "", "d41d8cd98f00b204e9800998ecf8427e")]
    [DataRow("md5", "abc", "900150983cd24fb0d6963f7d28e17f72")]
    [DataRow("md5", "x", "9dd4e461268c8034f5c8564e155c67a6")]
    [DataRow("md5", "h\u00e9llo", "be50e8478cf24ff3595bc7307fb91b50")]
    [DataRow("sha1", "abc", "a9993e364706816aba3e25717850c26c9cd0d89d")]
    [DataRow("sha1", "1", "356a192b7913b04c54574d18c28d46e6395428ab")]
    [DataRow("sha256", "abc", "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad")]
    [DataRow("sha512", "", "cf83e1357eefb8bdf1542850d66d8007d620e4050b5715dc83f4a921d36ce9ce47d0d13c5d85f2b0ff8318d2877eec2f63b931bd47417a81a538327af927da3e")]
    public void Digest_StringOrEmpty_GivesLowercaseHexOfUtf8Bytes(string name, string text, string expected)
    {
        MillerValue result = Call(name, MillerValue.FromString(text));

        Assert.AreEqual(MillerValueKind.String, result.Kind);
        Assert.AreEqual(expected, result.OutputText);
    }

    [TestMethod]
    [DataRow("md5")]
    [DataRow("sha1")]
    [DataRow("sha256")]
    [DataRow("sha512")]
    public void Digest_NotAString_GivesError(string name)
    {
        MillerValue[] notStrings =
        [
            MillerValue.Absent, MillerValue.Error, MillerValue.True, MillerValue.FromInt(1), MillerValue.FromFloat(1.5),
            MillerValue.InferFromText("1"), MillerValue.FromMap(new MillerMap()), MillerValue.FromArray([MillerValue.FromInt(1)]),
        ];

        foreach (MillerValue value in notStrings)
        {
            Assert.AreSame(MillerValue.Error, Call(name, value), value.TypeName);
        }
    }

    [TestMethod]
    public void Resolve_DigestWithNoArguments_GivesMillersCountError()
    {
        MillerFunctionResolution resolution = Registry.Resolve("md5", 0);

        Assert.AreEqual("mlr: function md5 invoked with 0 arguments; expected 1", resolution.Message);
    }

    private static MillerValue Call(string name, MillerValue argument) =>
        Registry.Resolve(name, 1).Implementation!(new MillerFunctionCall(name, [argument], MillerFunctionContextTests.CreateContext()));
}
