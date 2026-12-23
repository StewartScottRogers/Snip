namespace Snip.Bat.Themes.Selection;

[TestClass]
public sealed class ThemeListingTests
{
    private static readonly string[] Names = ["1337", "Monokai Extended", "Monokai Extended Light", "Nord"];

    [TestMethod]
    public void Write_NamesOnly_PrintsEachNameALine()
    {
        using StringWriter output = new();

        ThemeListing.Write(output, Names, "Nord", namesOnly: true);

        Assert.AreEqual("1337\nMonokai Extended\nMonokai Extended Light\nNord\n", output.ToString());
    }

    [TestMethod]
    public void Write_WithMarks_MarksTheSelectedAndTheDefaults()
    {
        using StringWriter output = new();

        ThemeListing.Write(output, Names, "Nord", namesOnly: false);

        Assert.AreEqual("1337\nMonokai Extended (default dark)\nMonokai Extended Light (default light)\nNord (default)\n", output.ToString());
    }

    [TestMethod]
    public void Write_SelectedIsTheDarkDefault_MarksItDefault()
    {
        using StringWriter output = new();

        ThemeListing.Write(output, Names, "Monokai Extended", namesOnly: false);

        Assert.AreEqual("1337\nMonokai Extended (default)\nMonokai Extended Light (default light)\nNord\n", output.ToString());
    }

    [TestMethod]
    public void Write_EmbeddedThemesPiped_PrintsBatsListWithoutDarkNeon()
    {
        using StringWriter output = new();

        ThemeListing.Write(output, EmbeddedThemes.Names, "Monokai Extended", namesOnly: true);

        Assert.HasCount(26, output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries));
        Assert.StartsWith("1337\nCatppuccin Frappe\n", output.ToString());
    }

    [TestMethod]
    public void Write_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ThemeListing.Write(null!, Names, "Nord", namesOnly: true));
        Assert.ThrowsExactly<ArgumentNullException>(() => ThemeListing.Write(TextWriter.Null, null!, "Nord", namesOnly: true));
    }
}
