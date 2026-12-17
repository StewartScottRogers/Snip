namespace Snip.Bat.Syntax.Definitions;

[TestClass]
public sealed class YamlSubsetReaderTests
{
    private static YamlMapping ReadMapping(string text) => (YamlMapping)YamlSubsetReader.Read(text);

    private static string ScalarAt(YamlMapping mapping, string key) => ((YamlScalar)mapping.Find(key)!).Value;

    private static SyntaxDefinitionException ReadFails(string text)
        => Assert.ThrowsExactly<SyntaxDefinitionException>(() => YamlSubsetReader.Read(text));

    [TestMethod]
    public void Read_DocumentStartWithCommentAndDocumentEnd_ReadsOnlyTheDocument()
    {
        string text = "%YAML 1.2\n--- #-----\nname: C\n...\n# after the end\nnot: read\n";

        YamlMapping mapping = ReadMapping(text);

        Assert.HasCount(1, mapping.Entries);
        Assert.AreEqual("C", ScalarAt(mapping, "name"));
    }

    [TestMethod]
    public void Read_PlainScalarOverSeveralLines_FoldsTheLines()
    {
        string text = "a: one\n  two\n\n  three\nb:\n  four\n  five\n  # comment\nc:\n  - six\n    seven\n  - eight\nd: last";

        YamlMapping mapping = ReadMapping(text);

        Assert.AreEqual("one two\nthree", ScalarAt(mapping, "a"));
        Assert.AreEqual("four five", ScalarAt(mapping, "b"));
        YamlSequence c = (YamlSequence)mapping.Find("c")!;
        Assert.AreEqual("six seven", ((YamlScalar)c.Items[0]).Value);
        Assert.AreEqual("eight", ((YamlScalar)c.Items[1]).Value);
        Assert.AreEqual("last", ScalarAt(mapping, "d"));
    }

    [TestMethod]
    public void Read_PlainScalarFollowedByAKeyOrItemLine_DoesNotFoldIt()
    {
        string text = "a:\n  - x\n    - y\n";

        SyntaxDefinitionException exception = ReadFails(text);

        Assert.AreEqual("line 3: this line is indented more than the sequence items before it", exception.Message);
    }

    [TestMethod]
    public void Read_QuotedScalarOverSeveralLines_FoldsUntilItCloses()
    {
        string text = "a: 'one\n    two\n\n    # three'\nb: \"x\n  y\"";

        YamlMapping mapping = ReadMapping(text);

        Assert.AreEqual("one two\n# three", ScalarAt(mapping, "a"));
        Assert.AreEqual("x y", ScalarAt(mapping, "b"));
    }

    [TestMethod]
    public void Read_FlowCollectionOverSeveralLines_SkipsCommentLinesUntilItCloses()
    {
        string text = "a: [\n    {match: x, scope: y},\n    # comment\n    {match: z},\n  ]\nb: 1";

        YamlMapping mapping = ReadMapping(text);

        YamlSequence a = (YamlSequence)mapping.Find("a")!;
        Assert.HasCount(2, a.Items);
        Assert.AreEqual("z", ScalarAt((YamlMapping)a.Items[1], "match"));
        Assert.AreEqual("1", ScalarAt(mapping, "b"));
    }

    [TestMethod]
    public void Read_AnchorsAndAliases_ShareTheAnchoredNode()
    {
        string text = "defs:\n  - &HEADING\n    markup.heading\n    entity.name\n  - &PLAIN plain # note\nuse: *HEADING\nalso: *PLAIN # comment\nmap: &MAP\n  k: v\nagain: *MAP";

        YamlMapping mapping = ReadMapping(text);

        Assert.AreEqual("markup.heading entity.name", ScalarAt(mapping, "use"));
        Assert.AreEqual("plain", ScalarAt(mapping, "also"));
        Assert.AreSame(mapping.Find("map"), mapping.Find("again"));
    }

    [TestMethod]
    public void Read_DirectiveAndDocumentStart_SkipsThemAndReadsTheMapping()
    {
        string text = "%YAML 1.2\n# comment\n---\nname: C\nscope: source.c # trailing comment\n";

        YamlMapping mapping = ReadMapping(text);

        Assert.AreEqual("C", ScalarAt(mapping, "name"));
        Assert.AreEqual("source.c", ScalarAt(mapping, "scope"));
        Assert.AreEqual(4, mapping.Line);
        Assert.IsNull(mapping.Find("missing"));
    }

    [TestMethod]
    public void Read_NestedMappingsAndSequences_ReadsTheTree()
    {
        string text = """
            contexts:
              main:
                - match: a
                  scope: x
                -
                  include: b
                - # comment
                  - inner
                - - nested
              other:
              - same indent
              empty:
            last: 1
            """;

        YamlMapping root = ReadMapping(text);

        YamlMapping contexts = (YamlMapping)root.Find("contexts")!;
        YamlSequence main = (YamlSequence)contexts.Find("main")!;
        Assert.HasCount(4, main.Items);
        Assert.AreEqual("x", ScalarAt((YamlMapping)main.Items[0], "scope"));
        Assert.AreEqual("b", ScalarAt((YamlMapping)main.Items[1], "include"));
        Assert.AreEqual("inner", ((YamlScalar)((YamlSequence)main.Items[2]).Items[0]).Value);
        Assert.AreEqual("nested", ((YamlScalar)((YamlSequence)main.Items[3]).Items[0]).Value);
        Assert.AreEqual("same indent", ((YamlScalar)((YamlSequence)contexts.Find("other")!).Items[0]).Value);
        Assert.AreEqual("", ScalarAt(contexts, "empty"));
        Assert.AreEqual("1", ScalarAt(root, "last"));
    }

    [TestMethod]
    public void Read_EmptyValues_ReadAsEmptyScalars()
    {
        string text = "a:\nb:\n  c: # comment\nd:\n-\n- e\n'f':";

        YamlMapping root = ReadMapping(text);

        Assert.AreEqual("", ScalarAt(root, "a"));
        Assert.AreEqual("", ScalarAt((YamlMapping)root.Find("b")!, "c"));
        YamlSequence d = (YamlSequence)root.Find("d")!;
        Assert.AreEqual("", ((YamlScalar)d.Items[0]).Value);
        Assert.AreEqual("e", ((YamlScalar)d.Items[1]).Value);
        Assert.AreEqual("", ScalarAt(root, "f"));
    }

    [TestMethod]
    public void Read_ValueOnItsOwnLine_ReadsTheScalar()
    {
        YamlMapping root = ReadMapping("a:\n  'quoted'\nb:");

        Assert.AreEqual("quoted", ScalarAt(root, "a"));
        Assert.AreEqual("", ScalarAt(root, "b"));
    }

    [TestMethod]
    public void Read_TopLevelScalar_ReadsIt()
    {
        YamlNode node = YamlSubsetReader.Read("http://example.com/a#b");

        Assert.AreEqual("http://example.com/a#b", ((YamlScalar)node).Value);
    }

    [TestMethod]
    public void Read_PlainScalarWithComment_EndsBeforeTheComment()
    {
        YamlNode node = YamlSubsetReader.Read("a # b: c");

        Assert.AreEqual("a", ((YamlScalar)node).Value);
    }

    [TestMethod]
    public void Read_QuotedScalars_DecodeQuotesAndEscapes()
    {
        string text = """
            single: 'it''s \n'
            double: "a\tb\n\x41\u00e9\U0001F600\\\"\/\ \0\a\b\v\f\r\e\N\_\L\P\	"
            'quoted key': 1
            "double key"  : 2
            """;

        YamlMapping root = ReadMapping(text);

        Assert.AreEqual("it's \\n", ScalarAt(root, "single"));
        Assert.AreEqual("a\tb\nA\u00e9\U0001F600\\\"/ \0\a\b\v\f\r\u001B\u0085\u00A0\u2028\u2029\t", ScalarAt(root, "double"));
        Assert.AreEqual("1", ScalarAt(root, "quoted key"));
        Assert.AreEqual("2", ScalarAt(root, "double key"));
    }

    [TestMethod]
    public void Read_FlowCollections_ReadSequencesAndMappings()
    {
        string text = "seq: [a, 'b c', [d], ]\nmap: {1: one, two: [x, y], three, four:, 'five': \"5\", six:6}\nempty: []\n";

        YamlMapping root = ReadMapping(text);

        YamlSequence seq = (YamlSequence)root.Find("seq")!;
        Assert.HasCount(3, seq.Items);
        Assert.AreEqual("b c", ((YamlScalar)seq.Items[1]).Value);
        Assert.AreEqual("d", ((YamlScalar)((YamlSequence)seq.Items[2]).Items[0]).Value);
        YamlMapping map = (YamlMapping)root.Find("map")!;
        Assert.AreEqual("one", ScalarAt(map, "1"));
        Assert.HasCount(2, ((YamlSequence)map.Find("two")!).Items);
        Assert.AreEqual("", ScalarAt(map, "three"));
        Assert.AreEqual("", ScalarAt(map, "four"));
        Assert.AreEqual("5", ScalarAt(map, "five"));
        Assert.AreEqual("", ScalarAt(map, "six:6"));
        Assert.IsEmpty(((YamlSequence)root.Find("empty")!).Items);
    }

    [TestMethod]
    public void Read_FlowCollectionAsSequenceItem_ReadsIt()
    {
        YamlSequence root = (YamlSequence)YamlSubsetReader.Read("- [p, q]\n- {r: s}\n");

        Assert.HasCount(2, ((YamlSequence)root.Items[0]).Items);
        Assert.AreEqual("s", ScalarAt((YamlMapping)root.Items[1], "r"));
    }

    [TestMethod]
    public void Read_LiteralBlockScalars_ApplyChomping()
    {
        string text = "clip: |\n  a\n    b\n\nstrip: |-\n  a\n\nkeep: |+ # comment\n  a\n\n\nnone: |\nafter: x\n";

        YamlMapping root = ReadMapping(text);

        Assert.AreEqual("a\n  b\n", ScalarAt(root, "clip"));
        Assert.AreEqual("a", ScalarAt(root, "strip"));
        Assert.AreEqual("a\n\n\n", ScalarAt(root, "keep"));
        Assert.AreEqual("", ScalarAt(root, "none"));
        Assert.AreEqual("x", ScalarAt(root, "after"));
    }

    [TestMethod]
    public void Read_FoldedBlockScalar_FoldsLineBreaks()
    {
        string text = "- >\n  a\n  b\n\n  c\n\n    d\n  e\n- >+\n\n- >-\n  x\n";

        YamlSequence root = (YamlSequence)YamlSubsetReader.Read(text);

        Assert.AreEqual("a b\nc\n\n  d\ne\n", ((YamlScalar)root.Items[0]).Value);
        Assert.AreEqual("\n", ((YamlScalar)root.Items[1]).Value);
        Assert.AreEqual("x", ((YamlScalar)root.Items[2]).Value);
    }

    [TestMethod]
    [DataRow("", 1, "the document is empty")]
    [DataRow("# only a comment\n", 2, "the document is empty")]
    [DataRow("a: 1\n\tb: 2", 2, "a tab indents this line; YAML indents with spaces only")]
    [DataRow("a: 1\n  b: 2", 2, "this line is indented more than the mapping keys before it")]
    [DataRow("a: 1\na: 2", 2, "duplicate key 'a'")]
    [DataRow("a: 1\nb", 2, "expected a 'key: value' line")]
    [DataRow("- a\n  - b", 2, "this line is indented more than the sequence items before it")]
    [DataRow("- a\nb: c", 2, "this line is outside the document's top-level block")]
    [DataRow("a: 'x' y", 1, "unexpected text after the value")]
    [DataRow("a: 'x", 1, "this quoted scalar is not closed")]
    [DataRow("a: \"x", 1, "this quoted scalar is not closed")]
    [DataRow("'x", 1, "this quoted scalar is not closed")]
    [DataRow("'x' y", 1, "unexpected text after the value")]
    [DataRow("'x':y", 1, "unexpected text after the value")]
    [DataRow("a: \"\\q\"", 1, "unknown escape '\\q' in a double-quoted scalar")]
    [DataRow("a: \"\\xZZ\"", 1, "unknown escape '\\x' in a double-quoted scalar")]
    [DataRow("a: \"\\x4", 1, "unknown escape '\\x' in a double-quoted scalar")]
    [DataRow("a: \"\\UFFFFFFFF\"", 1, "unknown escape '\\U' in a double-quoted scalar")]
    [DataRow("a: \"x\\", 1, "a double-quoted scalar ends in a lone backslash")]
    [DataRow("a: [x, y", 1, "expected ',' or ']': a flow collection must close")]
    [DataRow("a: ['x' y]", 1, "expected ',' or ']': a flow collection must close")]
    [DataRow("a: {x: 1", 1, "expected ',' or '}': a flow collection must close")]
    [DataRow("a: {x:", 1, "expected ',' or '}': a flow collection must close")]
    [DataRow("a: [x:", 1, "expected ',' or ']': a flow collection must close")]
    [DataRow("a: {[x]: 1}", 1, "a flow mapping key must be a scalar")]
    [DataRow("a: |2\n  x", 1, "unsupported block scalar header '|2'")]
    [DataRow("a: |\n    x\n  y", 3, "this line is indented more than the mapping keys before it")]
    [DataRow("a: 'x\n  y\nb: c", 1, "this quoted scalar is not closed")]
    [DataRow("a: *missing", 1, "the alias '*missing' names no anchor before it")]
    [DataRow("a: &x 1\nb: *x y", 2, "unexpected text after the alias")]
    [DataRow("--- x\na: 1", 2, "this line is outside the document's top-level block")]
    public void Read_MalformedDocument_FailsNamingTheLine(string text, int line, string problem)
    {
        SyntaxDefinitionException exception = ReadFails(text);

        Assert.AreEqual(line, exception.Line);
        Assert.AreEqual(problem, exception.Problem);
        Assert.AreEqual($"line {line}: {problem}", exception.Message);
    }

    [TestMethod]
    public void Read_NullText_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => YamlSubsetReader.Read(null!));
    }
}
