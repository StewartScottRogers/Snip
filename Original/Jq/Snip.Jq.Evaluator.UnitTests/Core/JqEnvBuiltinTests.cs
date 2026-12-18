using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>env</c>: jq-1.8.2 with <c>FOO=bar</c> in its environment gives <c>"bar"</c> for <c>env.FOO</c> and
/// <c>"object"</c> for <c>env|type</c>.
/// </summary>
[TestClass]
public sealed class JqEnvBuiltinTests
{
    [TestMethod]
    public void Invoke_HostEnvironment_GivesItsVariables()
    {
        FakeProcessHost host = new() { Environment = new JqObject([new("FOO", new JqString("bar"))]) };

        string actual = CoreProgramRunner.Run("env.FOO, (env|type)", "null", host);

        Assert.AreEqual("\"bar\"\n\"object\"", actual);
    }
}
