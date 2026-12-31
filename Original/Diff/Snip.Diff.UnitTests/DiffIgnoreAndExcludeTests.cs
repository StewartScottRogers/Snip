namespace Snip.Diff;

[TestClass]
public sealed class DiffIgnoreAndExcludeTests
{
    [TestMethod]
    [DataRow("-i", "Ab\n", "aB\n")]
    [DataRow("--ignore-case", "A\n", "a\n")]
    [DataRow("-w", "a b\n", "ab")]
    [DataRow("-b", "a  b \n", "a b\n")]
    [DataRow("-Z", "a \n", "a")]
    [DataRow("-E", "a\tb\n", "a       b\n")]
    [DataRow("--strip-trailing-cr", "a\r\n", "a\n")]
    public void IgnoredDifferences_LeaveTheFilesIdentical(string option, string old, string @new) =>
        Assert.AreEqual(
            (0, "Files a and b are identical\n", string.Empty),
            new DiffRun().With("a", old).With("b", @new).Run(option, "-s", "a", "b"));

    [TestMethod]
    public void BriefWithSomethingIgnored_ComparesLines()
    {
        DiffRun run = new DiffRun().With("a", "A\n").With("b", "a\n").With("c", "b\n");

        Assert.AreEqual((0, string.Empty, string.Empty), run.Run("-qi", "a", "b"));
        Assert.AreEqual((1, "Files a and c differ\n", string.Empty), run.Run("-qi", "a", "c"));
    }

    [TestMethod]
    public void StripTrailingCr_LeavesACrThatNoNewlineFollows()
    {
        DiffRun run = new DiffRun().With("a", "x\r\r\n\r").With("b", "x\ny");

        (_, string output, _) = run.Run("--strip-trailing-cr", "a", "b");

        Assert.AreEqual("1,2c1,2\n< x\r\n< \r\n\\ No newline at end of file\n---\n> x\n> y\n\\ No newline at end of file\n", output);
    }

    [TestMethod]
    public void Text_ComparesBinaryFilesByLines() =>
        Assert.AreEqual(
            (1, "1c1\n< \0a\n---\n> \0b\n", string.Empty),
            new DiffRun().With("a", "\0a\n").With("b", "\0b\n").Run("-a", "a", "b"));

    [TestMethod]
    public void BriefBinaryFiles_AreFiles() =>
        Assert.AreEqual(
            (1, "Files a and b differ\n", string.Empty),
            new DiffRun().With("a", "\0a\n").With("b", "\0b\n").Run("-q", "a", "b"));

    [TestMethod]
    [DataRow("*", "", true)]
    [DataRow("a*c", "abbc", true)]
    [DataRow("a*c", "abbd", false)]
    [DataRow("*.o", "x.o", true)]
    [DataRow("*hid", ".hid", true)]
    [DataRow("?", "a", true)]
    [DataRow("?", "ab", false)]
    [DataRow("a", "b", false)]
    [DataRow("[ab]x", "bx", true)]
    [DataRow("[!ab]", "c", true)]
    [DataRow("[^ab]", "a", false)]
    [DataRow("[a-c]", "b", true)]
    [DataRow("[a-c]", "d", false)]
    [DataRow("[b-c]", "a", false)]
    [DataRow("[a-]", "-", true)]
    [DataRow("[]a]", "]", true)]
    [DataRow("[\\]]", "]", true)]
    [DataRow("[a-\\c]", "c", true)]
    [DataRow("[[:digit:]]", "7", true)]
    [DataRow("[[:digit:]x]", "x", true)]
    [DataRow("[[:nope:]", ":", true)]
    [DataRow("[[:", ":", false)]
    [DataRow("a[", "a[", true)]
    [DataRow("[a", "[a", true)]
    [DataRow("\\*", "*", true)]
    [DataRow("\\*", "a", false)]
    [DataRow("a\\", "a\\", false)]
    [DataRow("[x-", "[x-", true)]
    [DataRow("[\\", "[\\", false)]
    [DataRow("[!", "[!", true)]
    [DataRow("a*", "a", true)]
    public void APattern_MatchesAsFnmatchDoes(string pattern, string name, bool expected) =>
        Assert.AreEqual(expected, new ExcludedNames([pattern], utf8: true).Excludes(name));

    [TestMethod]
    [DataRow("alnum", "a", "-")]
    [DataRow("alpha", "a", "1")]
    [DataRow("blank", " ", "a")]
    [DataRow("cntrl", "\u0001", "a")]
    [DataRow("graph", "a", " ")]
    [DataRow("lower", "a", "A")]
    [DataRow("print", " ", "\u0001")]
    [DataRow("punct", "+", "a")]
    [DataRow("space", "\t", "a")]
    [DataRow("upper", "A", "a")]
    [DataRow("xdigit", "f", "g")]
    [DataRow("blank", "\t", "a")]
    [DataRow("graph", "a", "\u0001")]
    [DataRow("punct", ".", "a")]
    public void ACharacterClass_HoldsItsOwn(string name, string held, string other)
    {
        ExcludedNames excluded = new([$"[[:{name}:]]"], utf8: true);

        Assert.AreEqual((true, false), (excluded.Excludes(held), excluded.Excludes(other)));
    }

    [TestMethod]
    public void OutsideUtf8_ACharacterIsAByte()
    {
        Assert.IsFalse(new ExcludedNames(["?"], utf8: false).Excludes("\u00e9"));
        Assert.IsTrue(new ExcludedNames(["??"], utf8: false).Excludes("\u00e9"));
    }

    [TestMethod]
    public void ManyStars_DoNotTakeExponentialTime() =>
        Assert.IsFalse(new ExcludedNames([string.Concat(Enumerable.Repeat("*a", 40)) + "b"], utf8: true).Excludes(new string('a', 200)));
}
