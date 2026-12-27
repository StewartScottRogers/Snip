using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.Paths;
using Snip.Jq.Evaluator.UnitTests.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Paths;

/// <summary>
/// The key and target combinations jq's <c>jv_set</c> refuses that no program reaches, because reading the key first
/// (<c>jv_get</c>) already fails. Their message has the form jq-1.8.2 gives for <c>[1,2] | .[[1]] = 5</c>:
/// <c>Cannot update field at array index of array</c>.
/// </summary>
[TestClass]
public sealed class JqValueSettingTests
{
    [TestMethod]
    [DataRow("[1]", "\"a\"", "Cannot update field at string index of array")]
    [DataRow("{}", "0", "Cannot update field at number index of object")]
    [DataRow("true", "{\"start\":0,\"end\":1}", "Cannot update field at object index of boolean")]
    public void Prepare_KeyTheTargetCannotTake_RaisesJqError(string target, string key, string expected)
    {
        JqValue targetValue = JqProgramRunner.ReadAll(target).Single();
        JqValue keyValue = JqProgramRunner.ReadAll(key).Single();

        JqError error = Assert.ThrowsExactly<JqError>(() => JqValueSetting.Prepare(targetValue, keyValue)(JqValue.Null));

        Assert.AreEqual(expected, error.Message);
    }
}
