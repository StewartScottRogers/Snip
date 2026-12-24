namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class FinalLinkTargetPathTests
{
    private static readonly string Root = Path.GetPathRoot(Path.GetFullPath("."))!;

    [TestMethod]
    [DataRow("w/f", "w/f", DisplayName = "no link")]
    [DataRow("w/./f/../g", "w/g", DisplayName = "dots")]
    [DataRow("../f", "f", DisplayName = "above the root")]
    [DataRow("w/rel", "w/real", DisplayName = "relative link")]
    [DataRow("w/chain", "w/real", DisplayName = "link to a link")]
    [DataRow("deep/in/dl/up", "v/real", DisplayName = "relative link seen through a linked directory")]
    [DataRow("w/gone", "w/no/where", DisplayName = "broken link")]
    public void Resolve_Path_FollowsEachLinkFromItsOwnDirectory(string path, string expected) =>
        Assert.AreEqual(FullPath(expected), FinalLinkTargetPath.Resolve(Path.Join(Root, path), ReadLinkText));

    [TestMethod]
    [DataRow("", "")]
    [DataRow("a/./b", "a/b")]
    [DataRow("a/../b", "b")]
    [DataRow("a/../../b", "../b")]
    [DataRow("../../b", "../../b")]
    [DataRow("d/l", "d/real")]
    [DataRow("d/up", "real")]
    public void Resolve_RelativePath_StaysRelative(string path, string expected) =>
        Assert.AreEqual(expected, FinalLinkTargetPath.Resolve(path, ReadRelativeLinkText)?.Replace(Path.DirectorySeparatorChar, '/'));

    [TestMethod]
    public void Resolve_AbsoluteLinkInARelativePath_StartsAtItsRoot() =>
        Assert.AreEqual(FullPath("v/real"), FinalLinkTargetPath.Resolve("d/abs", ReadRelativeLinkText));

    [TestMethod]
    public void Resolve_AbsoluteLink_StartsAgainAtItsRoot() =>
        Assert.AreEqual(FullPath("v/real"), FinalLinkTargetPath.Resolve(Path.Join(Root, "w", "abs"), ReadLinkText));

    [TestMethod]
    public void Resolve_LinkToItself_GivesNothing() =>
        Assert.IsNull(FinalLinkTargetPath.Resolve(Path.Join(Root, "w", "loop"), ReadLinkText));

    private static string FullPath(string path) => Path.GetFullPath(Path.Join(Root, path));

    private static string? ReadRelativeLinkText(string path) => path.Replace(Path.DirectorySeparatorChar, '/') switch
    {
        "d/l" => "real",
        "d/up" => "../real",
        "d/abs" => Path.Join(Root, "v", "real"),
        _ => null,
    };

    private static string? ReadLinkText(string path) => path[Root.Length..].Replace(Path.DirectorySeparatorChar, '/') switch
    {
        "w/rel" => "real",
        "w/chain" => "./rel",
        "w/gone" => "no/where",
        "w/loop" => "loop",
        "w/abs" => Path.Join(Root, "v", "real"),
        "deep/in/dl" => "../../d",
        "d/up" => "../v/real",
        _ => null,
    };
}
