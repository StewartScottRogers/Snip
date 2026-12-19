using Snip.Jq.Evaluator.UnitTests.Core;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Modules;

/// <summary>
/// <c>modulemeta</c>, measured from the pinned jq-1.8.2 binary with <c>-n -c -L lib</c> on <see cref="ModuleFixture"/>.
/// </summary>
[TestClass]
public sealed class JqModuleMetaBuiltinTests
{
    [TestMethod]
    [DataRow("b", "{\"name\":\"bmod\",\"version\":1,\"deps\":[{\"as\":\"a\",\"is_data\":false,\"relpath\":\"a\"},{\"is_data\":false,\"relpath\":\"inc\"}],\"defs\":[\"h/0\",\"_p/0\"]}")]
    [DataRow("a", "{\"deps\":[],\"defs\":[\"f/0\",\"g/0\"]}")]
    [DataRow("c", "{\"deps\":[],\"defs\":[\"m/0\"]}")]
    [DataRow("usesdata", "{\"deps\":[{\"as\":\"d\",\"is_data\":true,\"relpath\":\"d\"}],\"defs\":[\"f/0\",\"g/0\"]}")]
    [DataRow("meta", "{\"deps\":[{\"search\":\"./\",\"z\":[1],\"as\":\"a\",\"is_data\":false,\"relpath\":\"a\"}],\"defs\":[\"k/0\"]}")]
    [DataRow("mm2", "{\"deps\":[{\"is_data\":true,\"a\":1,\"as\":\"d\",\"relpath\":\"d\"}],\"z\":2,\"defs\":[\"f/0\"]}")]
    [DataRow("dups", "{\"deps\":[],\"defs\":[\"a/0\",\"b/1\",\"a/1\"]}")]
    [DataRow("dirmod", "null")]
    public void Invoke_ModuleName_GivesItsMetadataDepsAndDefs(string module, string expected)
    {
        string output = ModuleProgramRunner.Run($"\"{module}\" | modulemeta", ModuleFixture.Library());

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow("1 | modulemeta", "error: modulemeta input module name must be a string")]
    [DataRow("\"zz\" | modulemeta", "error: module not found: zz")]
    [DataRow("\"d\" | modulemeta", "error: module not found: d")]
    [DataRow("\"x/../y\" | modulemeta", "error: Relative paths to modules may not traverse to parent directories (x/../y)")]
    public void Invoke_NoModule_RaisesJqsError(string program, string expected)
    {
        string output = ModuleProgramRunner.Run(program, ModuleFixture.Library());

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow("\n")]
    [DataRow("\r\n")]
    public void Invoke_ModuleThatDoesNotParse_WritesItsErrorsAndGivesNull(string newline)
    {
        FakeProcessHost host = new();

        string output = ModuleProgramRunner.Run("\"m5\" | modulemeta", ModuleProgramRunner.Settings(ModuleFixture.Library(), newline: newline), host);

        Assert.AreEqual("null", output);
        string expected = "jq: error: Module metadata must be an object at /lib/m5.jq, line 1, column 8:\n    module 5; def a: 1;\n           ^\n".Replace("\n", newline, StringComparison.Ordinal);
        Assert.AreEqual(expected, string.Concat(host.Written.Select(text => ((JqString)text).Value)));
    }

    [TestMethod]
    public void Invoke_ModuleWithAMainExpression_WritesJqsErrorAndGivesNull()
    {
        FakeProcessHost host = new();

        string output = ModuleProgramRunner.Run("\"mainexpr\" | modulemeta", ModuleProgramRunner.Settings(ModuleFixture.Library(), newline: "\r\n"), host);

        Assert.AreEqual("null", output);
        Assert.AreEqual("jq: error: jq: error: library should only have function definitions, not a main expression\r\n", ((JqString)host.Written.Single()).Value);
    }
}
