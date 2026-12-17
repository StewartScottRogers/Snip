using System.Text;

namespace Snip.Jq.Lexer;

[TestClass]
public sealed class JqSourceLocationTests
{
    [TestMethod]
    [DataRow("abc", 0, 1, 1)]
    [DataRow("abc", 2, 1, 3)]
    [DataRow("a\nbc", 2, 2, 1)]
    [DataRow("a\nb\ncd", 6, 3, 3)]
    [DataRow("\tx", 1, 1, 2)]
    public void Locate_Offset_GivesLineAndByteColumn(string program, int offset, int line, int column)
    {
        JqSourceLocation location = JqSourceLocation.Locate(Encoding.UTF8.GetBytes(program), offset);

        Assert.AreEqual(new JqSourceLocation(line, column), location);
    }

    [TestMethod]
    public void Locate_AfterMultiByteCharacter_CountsBytes()
    {
        JqSourceLocation location = JqSourceLocation.Locate(Encoding.UTF8.GetBytes("é~"), 2);

        Assert.AreEqual(new JqSourceLocation(1, 3), location);
    }
}
