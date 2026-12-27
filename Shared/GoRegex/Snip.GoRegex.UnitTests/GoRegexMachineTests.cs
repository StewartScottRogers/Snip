using System.Text;

namespace Snip.GoRegex;

/// <summary>Holds <see cref="GoRegexMachine"/> to the answers of <see cref="GoRegexCopyingMachine"/>, the plain translation of Go's machine, and to its bounds on memory.</summary>
[TestClass]
public sealed class GoRegexMachineTests
{
    // More groups than are noted at once, so the program runs a second time.
    private const string ManyGroups = "()()()()()()()()()()()()()()()()";

    private static readonly string[] Atoms =
    [
        "a", "b", "ab", ".", "[ab]", "[^a]", "é", "\U0001F600", "\uFFFD", @"\w", @"\W", "_", "(?s:.)", "(?i:A)", "()", "(?:)", "", "[^\\x00-\\x{10FFFF}]",
        "^", "$", @"\A", @"\z", @"\b", @"\B", "(?m:^)", "(?m:$)",
    ];

    // The lone halves of a pair are .NET's text that is not valid, read as Go reads a byte that is not UTF-8.
    private static readonly string[] TextParts = ["a", "a", "a", "b", "b", "ab", "_", " ", "\n", "é", "\uFFFD", "\U0001F600", "\uD83D", "\uDE00"];

    private static readonly string[] Repeats = ["*", "+", "?", "*?", "+?", "??", "{2}", "{0,2}", "{1,3}?", "{2,}"];

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public void Match_GeneratedPatterns_AnswersAsTheCopyingMachine(int seed)
    {
        Random random = new(seed);
        int found = 0;
        for (int count = 0; count < 1500; count++)
        {
            string pattern = Pattern(random, 4);
            string[] texts = [string.Empty, Text(random), Text(random), Text(random)];
            found += AssertSameMatches(pattern, texts);
            found += AssertSameMatches(ManyGroups + pattern, texts);
            found += AssertSameMatches($"({pattern}){ManyGroups}", texts);
        }

        Assert.IsGreaterThan(10_000, found);
    }

    [TestMethod]
    [DataRow("(a*)*(a|a)*(a+)+b", "aaaaaaaa")]
    [DataRow("(a*)*(a|a)*(a+)+b", "aaaaaaaab aab")]
    [DataRow("(.*a)(.*a)(.*a)(.*a)(.*a)(.*a)(.*a)(.*a)(.*a)(.*a)(.*a)(.*a)(.*a)(.*a)(.*a)(.*a)(.*a)", "aaaaaaaaaaaaaaaaaaaaaaaa")]
    [DataRow("(?:(a)|(b)|(c)|(d)|(e)|(f)|(g)|(h)|(i)|(j)|(k)|(l)|(m)|(n)|(o)|(p)|(q)|(r))*", "abcdefghijklmnopqrabcabcabcabcrqp")]
    [DataRow("(?:(a)|(b))*c", "abababababababababababababababababababababc")]
    [DataRow("abc", "ababcabcababc")]
    [DataRow("(abc)()()()()()()()()()()()()()()()()", "ababcabcababc")]
    [DataRow("(|a)*(b|)+$", "aab")]
    public void Match_Pattern_AnswersAsTheCopyingMachine(string pattern, string text)
    {
        AssertSameMatches(pattern, [text, text[1..], string.Empty, text]);
    }

    [TestMethod]
    public void IsMatch_ThousandsOfGroups_DoesNotCopyThemForEachThread()
    {
        CompiledGoRegex regex = new($"^(?:{string.Concat(Enumerable.Repeat("(.*a)?", 2000))})$", GoRegexVersion.Go127);
        string text = new('a', 20);
        long before = GC.GetAllocatedBytesForCurrentThread();

        bool matched = regex.IsMatch(text);

        // A copy of the 4002 positions for each of 4000 threads would take 64 MB at the least.
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.IsTrue(matched);
        Assert.IsLessThan(16_000_000, allocated);
    }

    [TestMethod]
    public void IsMatch_ManyGroupsAndNoMatch_NotesNoGroup()
    {
        CompiledGoRegex regex = new($"^(?:{string.Join('|', Enumerable.Repeat("((a*)*(a|a)*(a+)+b)", 100))})$", GoRegexVersion.Go127);
        string text = new('a', 200);
        bool first = regex.IsMatch(text);
        long before = GC.GetAllocatedBytesForCurrentThread();

        bool second = regex.IsMatch(text);

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.IsFalse(first || second);
        Assert.IsLessThan(10_000, allocated);
    }

    [TestMethod]
    public void Match_OneRegexOnSeveralThreads_AnswersEachAsAlone()
    {
        CompiledGoRegex regex = new($"(?:(a)|(b))+(c){ManyGroups}", GoRegexVersion.Go127);
        string[] texts = [.. Enumerable.Range(0, 400).Select(number => new string('a', number % 7) + new string('b', number % 5) + "abc")];
        string[] expected = [.. texts.Select(text => Describe(regex.Match(text)))];
        string[] actual = new string[texts.Length];

        Parallel.For(0, texts.Length, index => actual[index] = Describe(regex.Match(texts[index])));

        CollectionAssert.AreEqual(expected, actual);
    }

    private static string Describe(System.Text.RegularExpressions.Match match) =>
        string.Join(' ', match.Groups.Values.Select(group => group.Success ? $"{group.Index}+{group.Length}" : "-"));

    /// <summary>Compares every match from every position of each text, all with one machine, as what a match leaves behind must not change the next.</summary>
    private static int AssertSameMatches(string pattern, string[] texts)
    {
        GoRegexParser parser = new(pattern, GoRegexVersion.Go127);
        GoRegexNode parsed = parser.Parse();
        GoRegexProgram program = GoRegexCompiler.Compile(parsed, parser.GroupNames.Count);
        GoRegexMachine machine = new(program);
        GoRegexCopyingMachine copying = new(program);
        int found = 0;
        foreach (string text in texts)
        {
            for (int position = 0; position <= text.Length; position++)
            {
                string expected = string.Join(' ', copying.Match(text, position).ToArray());
                string actual = string.Join(' ', machine.Match(text, position).ToArray());
                Assert.AreEqual(expected, actual, $"{pattern} from {position} of {string.Join(' ', text.Select(unit => $"{(int)unit:X4}"))}");
                found += expected.Length > 0 ? 1 : 0;
            }
        }

        return found;
    }

    private static string Pattern(Random random, int depth) => (depth == 0 ? 0 : random.Next(6)) switch
    {
        0 or 1 => Atoms[random.Next(Atoms.Length)],
        2 => Pattern(random, depth - 1) + Pattern(random, depth - 1),
        3 => $"(?:{Pattern(random, depth - 1)}|{Pattern(random, depth - 1)})",
        4 => $"({Pattern(random, depth - 1)})",
        _ => $"(?:{Pattern(random, depth - 1)}){Repeats[random.Next(Repeats.Length)]}",
    };

    private static string Text(Random random)
    {
        StringBuilder text = new();
        int parts = random.Next(9);
        for (int part = 0; part < parts; part++)
        {
            text.Append(TextParts[random.Next(TextParts.Length)]);
        }

        return text.ToString();
    }
}
