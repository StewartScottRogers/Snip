namespace Snip.Conformance.Diff;

/// <summary>Changes that alone are no difference, under <c>-B</c> and <c>-I</c>.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class DiffIgnorableDifferentialTests : DiffDifferentialCases
{
    [TestMethod]
    [DataRow("-B")]
    [DataRow("-B", "-u")]
    [DataRow("-B", "-c")]
    [DataRow("-B", "-q")]
    [DataRow("-B", "-U1")]
    [DataRow("-bB", "-s")]
    [DataRow("-wB", "-s")]
    [DataRow("-ZB", "-s")]
    [DataRow("-B", "-e")]
    [DataRow("-B", "-n")]
    [DataRow("-B", "-f")]
    [DataRow("-I", "x")]
    [DataRow("-I", "x", "-I", "^$", "-u")]
    [DataRow("-B", "-I", "x", "-c")]
    [DataRow("-I", "^x$", "-w")]
    [DataRow("-i", "-I", "^X$\\|^$")]
    [DataRow("-I", "[[:digit:][:space:]]\\{1,\\}", "-u")]
    [DataRow("-I", "^\\(x\\)\\1*$", "-u")]
    [DataRow("-I", "", "-s")]
    public async Task IgnorableChanges_MatchDiff(params string[] options)
    {
        foreach ((string old, string @new) in new[]
        {
            ("1\n2\n3\n4\n5\n6\n7\n8\n9\n", "1\nX\n3\n\n4\n5\n6\n7\n8\n9\n"),
            ("1\n\n2\n3\n4\n", "1\n2\n3\nx\n4\n"), ("a\nb\n", "a\n \t\nb\n"), ("a\nb\n", "a\n\r\nb\n"),
            ("1\n5\n", "1\n\nx\n5\n"), ("1\n5\n", "1\n x \n5\n"), ("x\n", "xx\nxxx\n"),
        })
        {
            await AssertMatchesDiffAsync(Files(old, @new), [.. options, "old", "new"]);
            await AssertMatchesDiffAsync(Files(old, @new), [.. options, "new", "old"]);
        }
    }

    // Blank and matching lines among changed ones, at every distance, so that hunks join and are dropped as diff does it.
    [TestMethod]
    [DataRow(41)]
    [DataRow(42)]
    [DataRow(43)]
    public async Task RandomIgnorableChanges_MatchDiff(int seed)
    {
        Random random = new(seed);
        string[] choices = ["", "x", "a", "b", "c", "d", "e"];
        for (int round = 0; round < 25; round++)
        {
            string[] lines = [.. Enumerable.Range(0, random.Next(5, 60)).Select(number => $"{number}")];
            List<string> edited = [.. lines];
            for (int edit = random.Next(1, 9); edit > 0; edit--)
            {
                int at = random.Next(edited.Count);
                if (random.Next(3) == 0)
                {
                    edited.RemoveAt(at);
                    edited.Add("x");
                }
                else
                {
                    edited.Insert(at, choices[random.Next(choices.Length)]);
                }
            }

            FixtureTreeBuilder fixture = Files(string.Concat(lines.Select(line => line + "\n")), string.Concat(edited.Select(line => line + "\n")));
            string context = $"-U{random.Next(5)}";
            await AssertMatchesDiffAsync(fixture, "-B", "-I", "^x$", context, "old", "new");
            await AssertMatchesDiffAsync(fixture, "-B", "-C", $"{random.Next(5)}", "new", "old");
            await AssertMatchesDiffAsync(fixture, "-I", "^x$", "old", "new");
        }
    }
}
