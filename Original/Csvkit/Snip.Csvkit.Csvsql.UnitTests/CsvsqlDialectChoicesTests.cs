using Snip.Csvkit.Agatesql.Dialects;

namespace Snip.Csvkit.Csvsql;

/// <summary>Pins that every <c>--dialect</c> csvsql accepts has a registered dialect, and that no other is registered.</summary>
[TestClass]
public sealed class CsvsqlDialectChoicesTests
{
    /// <summary><c>DIALECTS</c> (csvsql.py line 16) and the dialects <see cref="SqlDialectRegistry"/> holds are the same names.</summary>
    [TestMethod]
    public void Dialects_Choices_AreTheRegisteredDialectNames()
    {
        CollectionAssert.AreEqual(SqlDialectRegistry.Names.ToArray(), CsvsqlArguments.Dialects.Cast<string>().ToArray());
    }
}
