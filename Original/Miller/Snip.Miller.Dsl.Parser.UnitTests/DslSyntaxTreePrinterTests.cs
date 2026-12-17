namespace Snip.Miller.Dsl.Parser;

[TestClass]
public sealed class DslSyntaxTreePrinterTests
{
    [TestMethod]
    public void Print_Tree_IndentsFourSpacesPerLevel()
    {
        DslNode root = DslParser.Parse("$x = 1");

        string printed = DslSyntaxTreePrinter.Print(root);

        Assert.AreEqual(
            "\"block\" [tt:block] [nt:StatementBlock]\n"
            + "    \"=\" [tt:equals] [nt:Assignment]\n"
            + "        \"$x\" [tt:field_name] [nt:DirectFieldValue]\n"
            + "        \"1\" [tt:int_literal] [nt:int_literal]\n",
            printed);
    }

    [TestMethod]
    public void Print_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => DslSyntaxTreePrinter.Print(null!));
    }
}
