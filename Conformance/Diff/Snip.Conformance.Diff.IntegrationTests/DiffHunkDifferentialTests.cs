namespace Snip.Conformance.Diff;

/// <summary>Which lines are shown as changed, where the same edit can be shown in more than one way (ADR-0590, ADR-0591).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class DiffHunkDifferentialTests : DiffDifferentialCases
{
    [TestMethod]
    [DataRow("a b c", "a b b c")]
    [DataRow("a b b c", "a b c")]
    [DataRow("x x x", "x x")]
    [DataRow("p . q", "p . n . q")]
    [DataRow("a b a", "a b a b a")]
    [DataRow("q a a", "Z a a a")]
    [DataRow("a a q", "a a a Z")]
    [DataRow("a a a q", "a a")]
    [DataRow("a b b b c", "a Z b b c")]
    [DataRow("a b", "b a")]
    [DataRow("a b c a b b a", "c b a b a c")]
    [DataRow("b a a b", "a b c b")]
    [DataRow("a a a a a a a a b", "a b b b a b b b a b a b b b b b a b b b")]
    [DataRow("", "a b")]
    [DataRow("a b", "")]
    public async Task BothFormats_MatchDiff(string old, string @new)
    {
        FixtureTreeBuilder fixture = Files(Lines(old), Lines(@new));
        await AssertMatchesDiffAsync(fixture, "old", "new");
        foreach (string context in new[] { "-U0", "-U1", "-u" })
        {
            await AssertMatchesDiffAsync(fixture, context, "old", "new");
        }
    }

    [TestMethod]
    [DataRow(1, 12, 3)]
    [DataRow(2, 40, 2)]
    [DataRow(3, 60, 8)]
    [DataRow(4, 200, 40)]
    public async Task RandomFiles_MatchDiff(int seed, int longest, int letters)
    {
        Random random = new(seed);
        for (int round = 0; round < 20; round++)
        {
            FixtureTreeBuilder fixture = Files(Random(random, longest, letters), Random(random, longest, letters));
            await AssertMatchesDiffAsync(fixture, "old", "new");
            await AssertMatchesDiffAsync(fixture, "-u", "old", "new");
        }
    }

    [TestMethod]
    [DataRow(11, 2000, 20)]
    [DataRow(12, 8000, 20)]
    [DataRow(13, 20000, 20)]
    [DataRow(14, 20000, 100000)]
    [DataRow(15, 140000, 20)]
    public async Task LargeVeryDifferentFiles_MatchDiff(int seed, int lines, int letters)
    {
        Random random = new(seed);
        string old = string.Concat(Enumerable.Range(0, lines).Select(_ => $"{random.Next(letters)}\n"));
        string @new = string.Concat(Enumerable.Range(0, lines).Select(_ => $"{random.Next(letters)}\n"));

        await AssertMatchesDiffAsync(Files(old, @new), "old", "new");
    }

    // Blank lines and braces inside blocks that were rewritten, as in program text: here lines the other file has very many times
    // are left out of the matching.
    [TestMethod]
    [DataRow(21, 100, 3)]
    [DataRow(22, 800, 1)]
    [DataRow(23, 3000, 5)]
    public async Task RewrittenBlocksWithRepeatedLines_MatchDiff(int seed, int longest, int repeated)
    {
        Random random = new(seed);
        int next = 0;
        for (int round = 0; round < 12; round++)
        {
            int share = random.Next(1, 8);
            string Block(int most) => string.Concat(Enumerable.Range(0, random.Next(most))
                .Select(_ => random.Next(10) < share ? $"common{random.Next(repeated)}\n" : $"own{next++}\n"));
            string start = Block(longest);
            string end = Block(longest);

            await AssertMatchesDiffAsync(Files(start + Block(longest / 4) + end, start + Block(longest / 4) + end), "old", "new");
        }
    }

    private static string Random(Random random, int longest, int letters) =>
        string.Concat(Enumerable.Range(0, random.Next(longest + 1)).Select(_ => $"{random.Next(letters)}\n"));
}
