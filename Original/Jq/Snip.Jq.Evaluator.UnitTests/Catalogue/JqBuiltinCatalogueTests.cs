using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.UnitTests.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Catalogue;

/// <summary>
/// Builtins registered through the catalogue, called from programs with jq's C-function argument semantics: one call
/// per combination of argument outputs, the last argument varying slowest, as jq-1.8.2's <c>[(1,2) + (10,20)]</c>
/// gives <c>[11,12,21,22]</c>.
/// </summary>
[TestClass]
public sealed class JqBuiltinCatalogueTests
{
    [TestMethod]
    public void ARegisteredBuiltinIsCalledFromAProgram()
    {
        JqBuiltinCatalogue catalogue = new();
        catalogue.Register(new Pair());

        Assert.AreEqual("[[\"x\",1,10],[\"x\",2,10],[\"x\",1,20],[\"x\",2,20]]", JqProgramRunner.Run("[pair(1, 2; 10, 20)]", "\"x\"", catalogue));
    }

    [TestMethod]
    public void AJqDefinitionHidesABuiltinOfTheSameNameAndArity()
    {
        JqBuiltinCatalogue catalogue = new();
        catalogue.Register(new Pair());

        Assert.AreEqual("0", JqProgramRunner.Run("def pair(a; b): 0; pair(1; 2)", "null", catalogue));
    }

    [TestMethod]
    public void ALaterRegistrationReplacesAnEarlierOne()
    {
        JqBuiltinCatalogue catalogue = new();
        catalogue.Register(new Pair());
        Pair replacement = new();
        catalogue.Register(replacement);

        Assert.IsTrue(catalogue.TryFind("pair", 2, out IJqBuiltin? found));
        Assert.AreSame(replacement, found);
        Assert.IsFalse(catalogue.TryFind("pair", 1, out _));
        Assert.ThrowsExactly<ArgumentNullException>(() => catalogue.Register(null!));
    }

    [TestMethod]
    public void ABuiltinsErrorIsAJqError()
    {
        JqBuiltinCatalogue catalogue = new();
        catalogue.Register(new Format());

        Assert.AreEqual("\"<[1]>\"\n\"x<[1]>\"", JqProgramRunner.Run("@base64, @base64 \"x\\(.)\"", "[1]", catalogue));
        Assert.AreEqual("\"caught\"", JqProgramRunner.Run("try (\"bad\" | @base64) catch \"caught\"", "null", catalogue));
    }

    private sealed class Pair : IJqBuiltin
    {
        public string Name => "pair";

        public int Arity => 2;

        public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => new JqArray([input, arguments[0], arguments[1]]);
    }

    private sealed class Format : IJqBuiltin
    {
        public string Name => "format";

        public int Arity => 1;

        public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => input is JqString
            ? throw new JqError("strings refused")
            : new JqString($"<{JqProgramRunner.Dump(input)}>");
    }
}
