using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Syntax.Selection.Catalogue;

[TestClass]
public sealed class SyntaxCatalogueTests
{
    [TestMethod]
    public void LoadEmbedded_EveryResource_LoadsPlainTextFirstAndThenEachInBatOrder()
    {
        IReadOnlyList<string> resources = EmbeddedSyntaxResources.ListInBatOrder();

        SyntaxCatalogue catalogue = SyntaxCatalogue.LoadEmbedded();

        Assert.HasCount(resources.Count + 1, catalogue.Syntaxes);
        Assert.AreEqual("Plain Text", catalogue.Syntaxes[0].Name);
        Assert.AreEqual("ASP", catalogue.Syntaxes[1].Name);
    }

    [TestMethod]
    public void LoadPlainText_Always_IsSyntectsPlainTextSyntax()
    {
        SyntaxDefinition plainText = SyntaxCatalogue.LoadPlainText();

        Assert.AreEqual("Plain Text", plainText.Name);
        Assert.AreEqual("text.plain", plainText.Scope);
        Assert.IsFalse(plainText.Hidden);
        CollectionAssert.AreEqual(new[] { "txt" }, plainText.FileExtensions.ToArray());
        Assert.IsEmpty(plainText.Contexts["main"].Patterns);
    }

    [TestMethod]
    public void FindByExtension_SeveralSyntaxesClaimIt_TakesTheLastIgnoringAsciiCase()
    {
        SyntaxCatalogue catalogue = new([Syntax("First", "js"), Syntax("Second", "JS"), Syntax("Third", "py")]);

        Assert.AreEqual("Second", catalogue.FindByExtension("Js")?.Name);
        Assert.IsNull(catalogue.FindByExtension("rb"));
        Assert.IsNull(catalogue.FindByExtension("p"));
    }

    [TestMethod]
    public void FindByExtension_NonAsciiLetters_ComparesThemExactly()
    {
        SyntaxCatalogue catalogue = new([Syntax("Accented", "é")]);

        Assert.IsNull(catalogue.FindByExtension("É"));
        Assert.AreEqual("Accented", catalogue.FindByExtension("é")?.Name);
    }

    [TestMethod]
    public void FindByToken_ExtensionAndNameBothMatch_PrefersTheExtension()
    {
        SyntaxCatalogue catalogue = new([Syntax("c++", "x"), Syntax("C++", "cpp", "c++"), Syntax("Other", "o")]);

        Assert.AreEqual("C++", catalogue.FindByToken("c++")?.Name);
        Assert.AreEqual("Other", catalogue.FindByToken("OTHER")?.Name);
        Assert.IsNull(catalogue.FindByToken("missing"));
    }

    [TestMethod]
    public void Constructor_NullSyntaxes_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new SyntaxCatalogue(null!));
    }

    internal static SyntaxDefinition Syntax(string name, params string[] extensions)
        => new(name, "source.test", extensions, null, false, new Dictionary<string, string>(), new Dictionary<string, SyntaxContext>());
}
