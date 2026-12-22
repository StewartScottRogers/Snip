using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Sqlite.Connections;

namespace Snip.Csvkit.Sqlite.UnitTests.Connections;

/// <summary>SQLAlchemy 2.1.10 <c>engine/url.py</c>: <c>_parse_url</c> (lines 914-971) and <c>render_as_string</c> (lines 660-697).</summary>
[TestClass]
public sealed class DatabaseUrlTests
{
    [TestMethod]
    public void Parse_EveryPart_FindsEach()
    {
        DatabaseUrl url = DatabaseUrl.Parse("postgresql+psycopg2://us%65r:p%40ss%2Fword@db.example:5432/my%20db?b=2&a=x+y%26&b=3&blank=&none");

        Assert.AreEqual("postgresql+psycopg2", url.DriverName);
        Assert.AreEqual("user", url.UserName);
        Assert.AreEqual("p@ss/word", url.Password);
        Assert.AreEqual("db.example", url.Host);
        Assert.AreEqual(new BigInteger(5432), url.Port);
        Assert.AreEqual("my db", url.Database);
        CollectionAssert.AreEqual(new[] { "b", "a" }, url.Query.Keys.ToArray());
        CollectionAssert.AreEqual(new[] { "2", "3" }, url.Query["b"].ToArray());
        CollectionAssert.AreEqual(new[] { "x y&" }, url.Query["a"].ToArray());
    }

    [TestMethod]
    public void Parse_OnlyAScheme_HasNoOtherPart()
    {
        DatabaseUrl url = DatabaseUrl.Parse("sqlite://");

        Assert.IsTrue(new object?[] { url.UserName, url.Password, url.Host, url.Port, url.Database }.All(part => part is null));
        Assert.IsEmpty(url.Query);
    }

    [TestMethod]
    [DataRow("sqlite:///", "")]
    [DataRow("sqlite:///:memory:", ":memory:")]
    [DataRow("sqlite:///relative/x.db", "relative/x.db")]
    [DataRow("sqlite:////absolute/x.db", "/absolute/x.db")]
    [DataRow(@"sqlite:///C:\dir\x.db", @"C:\dir\x.db")]
    [DataRow("sqlite:///100%.db", "100%.db")]
    [DataRow("sqlite:///a+b%2Bc%zz.db", "a+b+c%zz.db")]
    [DataRow("sqlite:///%C3%A9%FF.db", "é�.db")]
    public void Parse_Database_IsWhatFollowsTheThirdSlashUnquoted(string text, string expected)
    {
        Assert.AreEqual(expected, DatabaseUrl.Parse(text).Database);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("x.db")]
    [DataRow("sqlite:/x.db")]
    [DataRow("my-db://host")]
    [DataRow(" sqlite://")]
    public void Parse_NotAUrl_IsSqlalchemysError(string text)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => DatabaseUrl.Parse(text));

        Assert.AreEqual("ArgumentError", error.TypeName);
        Assert.AreEqual("Could not parse SQLAlchemy URL from given URL string", error.Message);
    }

    [TestMethod]
    [DataRow("sqlite://:memory:", "memory:")]
    [DataRow("mysql://host:/db", "")]
    public void Parse_PortThatIsNoInteger_IsPythonsError(string text, string port)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => DatabaseUrl.Parse(text));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual($"invalid literal for int() with base 10: '{port}'", error.Message);
    }

    [TestMethod]
    [DataRow("mysql://bob:secret@host:3306/a%20b%3F?z=1&a=x+y%26&z=2", "mysql://bob:***@host:3306/a b%3F?a=x+y%26&z=1&z=2")]
    [DataRow("mysql://b%3Ab:@[::1]", "mysql://b%3Ab:***@[::1]")]
    [DataRow("mysql://bob@", "mysql://bob@")]
    [DataRow("sqlite:///é.db", "sqlite:///%C3%A9.db")]
    public void ToString_Url_HidesThePassword(string text, string expected)
    {
        Assert.AreEqual(expected, DatabaseUrl.Parse(text).ToString());
    }
}
