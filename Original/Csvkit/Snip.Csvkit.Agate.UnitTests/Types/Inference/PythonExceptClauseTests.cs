using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Types.Inference;

/// <summary>Pins <see cref="PythonExceptClause"/>: Python's <c>except (A, B):</c> takes only the types it names.</summary>
[TestClass]
public sealed class PythonExceptClauseTests
{
    /// <summary>A named type gives the replacement to raise.</summary>
    [TestMethod]
    public void Replace_NamedType_GivesTheReplacement()
    {
        AgateCastException replacement = new("cast");

        Exception result = PythonExceptClause.Replace(new PythonException("ValueError", "bad"), ["TypeError", "ValueError"], replacement);

        Assert.AreSame(replacement, result);
    }

    /// <summary>A type the clause does not name propagates: the caught exception itself is raised again.</summary>
    [TestMethod]
    public void Replace_UnnamedType_GivesTheCaughtException()
    {
        PythonException keyError = new("KeyError", "'x'");

        Exception result = PythonExceptClause.Replace(keyError, ["ValueError"], new AgateCastException("unused"));

        Assert.AreSame(keyError, result);
    }
}
