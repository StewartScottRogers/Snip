using Snip.Bat.Decorations.Style;

namespace Snip.Bat.Decorations.Tests.Style;

/// <summary>Pins NonblankLineNumbers to bat 0.27.0's measured -b numbering.</summary>
[TestClass]
public sealed class NonblankLineNumbersTests
{
    [TestMethod]
    public void Next_MixedLines_NumbersOnlyLinesThatAreNotEmpty()
    {
        NonblankLineNumbers numbers = new();

        int?[] shown = [.. new[] { "a\n", "\n", "\r\n", "   \n", "\t\n", "b" }.Select(numbers.Next)];

        CollectionAssert.AreEqual(new int?[] { 1, null, null, 2, 3, 4 }, shown);
    }

    [TestMethod]
    public void Next_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new NonblankLineNumbers().Next(null!));
    }
}
