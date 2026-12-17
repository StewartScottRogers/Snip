using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Engine;

/// <summary>
/// What the host supplies: inputs for <c>input</c> and <c>inputs</c>, <c>$ENV</c> and global variables. Outputs
/// measured from jq-1.8.2 (<c>jq -n -c PROGRAM</c> on the inputs <c>1 2 3</c>, or none).
/// </summary>
[TestClass]
public sealed class JqRunContextTests
{
    [TestMethod]
    [DataRow("[inputs]", "1 2 3", "[1,2,3]")]
    [DataRow("input, input", "1 2 3", "1\n2")]
    [DataRow("[inputs]", "", "[]")]
    [DataRow("input", "", ": break")]
    [DataRow("try input catch .", "", "\"break\"")]
    public void InputsComeFromTheHostsSource(string program, string inputs, string expected)
    {
        JqRunContext context = new() { Inputs = new QueuedInputs(JqProgramRunner.ReadAll(inputs)) };

        Assert.AreEqual(expected, JqProgramRunner.Run(program, "null", context: context));
    }

    [TestMethod]
    public void ByDefaultNoInputsAreLeft()
    {
        Assert.AreEqual(": break", JqProgramRunner.Run("input"));
    }

    [TestMethod]
    public void EnvIsTheHostsEnvironmentObject()
    {
        JqRunContext context = new() { Environment = new JqObject([new("HOME", new JqString("/home/a"))]) };

        Assert.AreEqual("\"/home/a\"", JqProgramRunner.Run("$ENV.HOME", context: context));
        Assert.AreEqual("{}", JqProgramRunner.Run("$ENV"));
    }

    [TestMethod]
    public void GlobalVariablesAreBoundAndShadowable()
    {
        JqRunContext context = new() { Variables = new Dictionary<string, JqValue> { ["name"] = new JqString("v") } };
        JqCompilation compilation = new JqCompiler(new Snip.Jq.Evaluator.Catalogue.JqBuiltinCatalogue()).Compile("$name, (1 as $name | $name)", ["name"]);

        string[] outputs = [.. compilation.Run(JqValue.Null, context).Select(value => value is JqString text ? text.Value : "1")];

        CollectionAssert.AreEqual(new[] { "v", "1" }, outputs);
    }

    private sealed class QueuedInputs(IEnumerable<JqValue> values) : IJqInputSource
    {
        private readonly Queue<JqValue> queue = new(values);

        public bool TryReadNext([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out JqValue? value)
        {
            return queue.TryDequeue(out value);
        }
    }
}
