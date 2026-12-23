namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>Miller's <c>logifit</c>. Every expected value was measured with mlr 6.24.0: <c>mlr -n put 'end{print typeof(...), ...}'</c>.</summary>
[TestClass]
public sealed class LogisticFitFunctionTests
{
    [TestMethod]
    [DataRow("logifit", "1 2 3", "float 0.9933071490757153")]
    [DataRow("logifit", "0.5 -1 0", "float 0.3775406687981454")]
    [DataRow("logifit", "2 1.5 -4", "float 0.2689414213699951")]
    [DataRow("logifit", "-1 709.5 0", "float 0")]
    [DataRow("logifit", "2.8850979324826493 -1.2192195310346872 -6.427008559194862", "float 0.00004798489454939881")]
    [DataRow("logifit", "1 -Infinity 1", "float 0")]
    [DataRow("logifit", "NaN 1 1", "float NaN")]
    [DataRow("logifit", "absent 1 2", "absent ")]
    [DataRow("logifit", "1 absent 2", "absent ")]
    [DataRow("logifit", "1 2 absent", "absent ")]
    [DataRow("logifit", "error 1 2", "error (error)")]
    [DataRow("logifit", "empty 1 2", "error (error)")]
    [DataRow("logifit", "1 empty 2", "error (error)")]
    [DataRow("logifit", "1 2 s:abc", "error (error)")]
    [DataRow("logifit", "true 1 2", "error (error)")]
    [DataRow("logifit", "map 1 2", "error (error)")]
    public void Call_Arguments_GivesMillersAnswer(string name, string arguments, string expected)
    {
        string actual = MathCalls.Evaluate(name, arguments);

        Assert.AreEqual(expected, actual);
    }
}
