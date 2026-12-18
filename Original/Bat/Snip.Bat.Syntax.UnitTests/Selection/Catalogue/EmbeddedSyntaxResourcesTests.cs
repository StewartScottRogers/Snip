using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Syntax.Selection.Catalogue;

[TestClass]
public sealed class EmbeddedSyntaxResourcesTests
{
    [TestMethod]
    public void ListInBatOrder_EveryResource_LoadsThroughTheDefinitionLoader()
    {
        IReadOnlyList<string> resources = EmbeddedSyntaxResources.ListInBatOrder();
        List<string> failures = [];

        foreach (string resource in resources)
        {
            try
            {
                SyntaxDefinitionLoader.Load(EmbeddedSyntaxResources.ReadText(resource), EmbeddedSyntaxResources.FileStem(resource));
            }
            catch (SyntaxDefinitionException exception)
            {
                failures.Add($"{resource}: {exception.Message}");
            }
        }

        Assert.HasCount(206, resources);
        Assert.AreEqual(string.Empty, string.Join(Environment.NewLine, failures));
    }

    [TestMethod]
    public void ListInBatOrder_EveryResource_StartsWithPackagesAndEndsWithExtra()
    {
        IReadOnlyList<string> resources = EmbeddedSyntaxResources.ListInBatOrder();

        Assert.StartsWith("Assets/Packages/", resources[0]);
        Assert.StartsWith("Assets/Extra/", resources[^1]);
    }

    [TestMethod]
    public void CompareInBatOrder_MixedPaths_PutsPackagesFirstAndSortsComponentByComponent()
    {
        string[] names =
        [
            "Assets/Extra/A.sublime-syntax",
            "Assets/Packages/Git Formats/Git Attributes.sublime-syntax",
            "Assets/Packages/Git.sublime-syntax",
            "Assets/Packages/Git Formats.sublime-syntax",
            "Assets/Packages/Git Formats/Sub/B.sublime-syntax",
        ];

        Array.Sort(names, EmbeddedSyntaxResources.CompareInBatOrder);

        CollectionAssert.AreEqual(
            new[]
            {
                "Assets/Packages/Git Formats/Git Attributes.sublime-syntax",
                "Assets/Packages/Git Formats/Sub/B.sublime-syntax",
                "Assets/Packages/Git Formats.sublime-syntax",
                "Assets/Packages/Git.sublime-syntax",
                "Assets/Extra/A.sublime-syntax",
            },
            names);
    }

    [TestMethod]
    public void CompareInBatOrder_OnePathAPrefixOfTheOther_PutsThePrefixFirst()
    {
        Assert.IsLessThan(0, EmbeddedSyntaxResources.CompareInBatOrder("Assets/Extra/A", "Assets/Extra/A/B"));
        Assert.AreEqual(0, EmbeddedSyntaxResources.CompareInBatOrder("Assets/Extra/A", "Assets/Extra/A"));
    }

    [TestMethod]
    public void ReadText_UnknownResource_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => EmbeddedSyntaxResources.ReadText("Assets/Packages/None.sublime-syntax"));
    }

    [TestMethod]
    public void FileStem_ResourceName_DropsTheFoldersAndTheExtension()
    {
        Assert.AreEqual("C#", EmbeddedSyntaxResources.FileStem("Assets/Packages/C#/C#.sublime-syntax"));
    }

    [TestMethod]
    public void NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => EmbeddedSyntaxResources.FileStem(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => EmbeddedSyntaxResources.CompareInBatOrder(null!, "a"));
        Assert.ThrowsExactly<ArgumentNullException>(() => EmbeddedSyntaxResources.CompareInBatOrder("a", null!));
    }
}
