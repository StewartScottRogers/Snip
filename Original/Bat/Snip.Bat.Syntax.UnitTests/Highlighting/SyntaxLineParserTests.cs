using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Syntax.Highlighting;

// Expected scopes are derived by hand from syntect 5.3's src/parsing/parser.rs (exec_pattern, push_meta_ops, perform_op,
// find_best_match, search) and yaml_load.rs (embed, __start and __main), which bat 0.27.0 uses.
[TestClass]
public sealed class SyntaxLineParserTests
{
    private static SyntaxLineParser ParserOf(string contexts)
    {
        SyntaxDefinition syntax = HighlightingTestSyntax.Load(contexts);
        return new SyntaxLineParser(new LinkedSyntaxSet([syntax]), syntax);
    }

    [TestMethod]
    public void ParseLine_FirstLine_PushesTheSyntaxScopeAtZeroThenTheMatchScope()
    {
        SyntaxDefinition syntax = HighlightingTestSyntax.Load("""
              main:
                - match: \bif\b
                  scope: keyword.t
            """);

        IReadOnlyList<ScopeStackChange> changes = new SyntaxLineParser(new LinkedSyntaxSet([syntax]), syntax).ParseLine("if\n");

        CollectionAssert.AreEqual(
            new ScopeStackChange[] { new(0, new PushScopeOperation("source.t")), new(0, new PushScopeOperation("keyword.t")), new(2, new PopScopesOperation(1)) },
            changes.ToArray());
    }

    [TestMethod]
    public void ParseLine_PushAndPop_ApplyMetaScopeToTheWholeContextAndMetaContentScopeBetweenTheMatches()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: '"'
                  scope: punctuation.begin
                  push: string
              string:
                - meta_scope: string.quoted
                  meta_content_scope: string.content
                - match: '"'
                  scope: punctuation.end
                  pop: true
            """, "a\"b\"c\n");

        HighlightingTestSyntax.AssertRuns(
            new[] { "a=source.t", "\"=source.t string.quoted punctuation.begin", "b=source.t string.quoted string.content", "\"=source.t string.quoted punctuation.end", "c\\n=source.t" },
            runs);
    }

    [TestMethod]
    public void ParseLine_Set_GivesTheMatchBothContextsMetaScopesAndReplacesTheTopContext()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: '<'
                  push: first
              first:
                - meta_scope: meta.first
                - match: '!'
                  scope: keyword.bang
                  set: second
              second:
                - meta_scope: meta.second
                - meta_content_scope: content.second
                - match: '>'
                  pop: true
            """, "<x!y>z\n");

        HighlightingTestSyntax.AssertRuns(
            new[] { "<x=source.t meta.first", "!=source.t meta.first meta.second keyword.bang", "y=source.t meta.second content.second", ">=source.t meta.second", "z\\n=source.t" },
            runs);
    }

    [TestMethod]
    public void ParseLine_Captures_ScopeEachGroupOuterFirstAndSkipEmptyOrMissingGroups()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: '((a)b)(c)?(d*)=(\d+)'
                  scope: meta.assign
                  captures:
                    2: inner
                    1: outer
                    3: unused
                    4: empty
                    5: constant.numeric
            """, "ab=12\n");

        HighlightingTestSyntax.AssertRuns(
            new[] { "a=source.t meta.assign outer inner", "b=source.t meta.assign outer", "==source.t meta.assign", "12=source.t meta.assign constant.numeric", "\\n=source.t" },
            runs);
    }

    [TestMethod]
    public void ParseLine_Include_TriesTheIncludedPatternsInPlaceAndSkipsAnIncludeThatDoesNotResolve()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - include: missing
                - include: keywords
                - match: \w+
                  scope: word
              keywords:
                - match: \bfor\b
                  scope: keyword.for
            """, "for x\n");

        HighlightingTestSyntax.AssertRuns(new[] { "for=source.t keyword.for", " =source.t", "x=source.t word", "\\n=source.t" }, runs);
    }

    [TestMethod]
    public void ParseLine_Prototype_AppliesInContextsThatIncludeItButNotInContextsThePrototypeReaches()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              prototype:
                - include: comments
              comments:
                - match: '#'
                  scope: hash
                - match: '/\*'
                  push: block
                - match: '<'
                  push:
                    - match: '>'
                      pop: true
              block:
                - meta_scope: comment.block
                - include: scope:source.absent
                - match: '\*/'
                  pop: true
                - match: '@'
                  set: doc
              doc:
                - meta_scope: comment.doc
                - match: '\*/'
                  pop: true
                - match: '%'
                  set: block
              main:
                - match: '"'
                  push: string
              string:
                - meta_scope: string
                - match: '"'
                  pop: true
            """, "a#\"#\"/*#@#*/#\n");

        HighlightingTestSyntax.AssertRuns(
            new[]
            {
                "a=source.t", "#=source.t hash", "\"=source.t string", "#=source.t string hash", "\"=source.t string", "/*#=source.t comment.block",
                "@=source.t comment.block comment.doc", "#*/=source.t comment.doc", "#=source.t hash", "\\n=source.t",
            },
            runs);
    }

    [TestMethod]
    public void ParseLine_MainWithoutPrototype_DoesNotApplyThePrototypeAtTheTop()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              prototype:
                - match: '#'
                  scope: hash
              main:
                - meta_include_prototype: false
                - match: x
                  scope: ex
            """, "#x\n");

        HighlightingTestSyntax.AssertRuns(new[] { "#=source.t", "x=source.t ex", "\\n=source.t" }, runs);
    }

    [TestMethod]
    public void ParseLine_SyntaxWithoutMain_GivesEveryLineTheSyntaxScope()
    {
        SyntaxDefinition syntax = new("Test", "source.t", [], null, false, new Dictionary<string, string>(), new Dictionary<string, SyntaxContext>());

        string[] runs = HighlightingTestSyntax.ParseWith(new LinkedSyntaxSet([syntax]), syntax, "x\n");

        HighlightingTestSyntax.AssertRuns(new[] { "x\\n=source.t" }, runs);
    }

    [TestMethod]
    public void ParseLine_WithPrototype_AppliesInEveryContextAboveThePushUntilAWithPrototypePatternPushes()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: '\('
                  push: parens
                  with_prototype:
                    - match: '!'
                      scope: bang
                    - match: '\{'
                      push: braces
              parens:
                - match: '\['
                  push: brackets
                - match: '\)'
                  pop: true
              brackets:
                - match: '\]'
                  pop: true
              braces:
                - meta_scope: braces
                - match: '\}'
                  pop: true
            """, "(![!]{!})!\n");

        HighlightingTestSyntax.AssertRuns(
            new[] { "(=source.t", "!=source.t bang", "[=source.t", "!=source.t bang", "]=source.t", "{!}=source.t braces", ")!\\n=source.t" },
            runs);
    }

    [TestMethod]
    public void ParseLine_EmbedWithEscape_ScopesTheEmbeddedTextAndEndsItAtTheEscapeBeforeAnyEmbeddedMatch()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: '<<'
                  scope: punct.open
                  embed: inner
                  embed_scope: meta.embedded
                  escape: '>>'
                  escape_captures:
                    0: punct.close
              inner:
                - match: '[\d>]'
                  scope: number
            """, "a<<1>>2\n");

        HighlightingTestSyntax.AssertRuns(
            new[] { "a=source.t", "<<=source.t punct.open", "1=source.t meta.embedded number", ">>=source.t punct.close", "2\\n=source.t" },
            runs);
    }

    [TestMethod]
    public void ParseLine_EmbedWithPrototype_UsesTheWithPrototypeInsteadOfTheEscapeLookahead()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: '<<'
                  scope: punct.open
                  embed: inner
                  embed_scope: meta.embedded
                  escape: '>>'
                  with_prototype:
                    - match: '!'
                      scope: bang
              inner:
                - match: \d
                  scope: number
            """, "<<!>>\n");

        HighlightingTestSyntax.AssertRuns(new[] { "<<=source.t punct.open", "!=source.t meta.embedded bang", ">>\\n=source.t meta.embedded" }, runs);
    }

    [TestMethod]
    public void ParseLine_ReferencesToAnotherSyntax_ResolveByScopeByFileAndBySubContext()
    {
        SyntaxDefinition inner = HighlightingTestSyntax.Load("""
              main:
                - match: \d
                  scope: number
                - match: '\]'
                  pop: true
              words:
                - match: \w
                  scope: word
                - match: ';'
                  pop: true
            """, "Inner", "source.inner");
        SyntaxDefinition outer = HighlightingTestSyntax.Load("""
              main:
                - match: '<'
                  embed: scope:source.inner
                  escape: '>'
                - match: '\['
                  push: Packages/Inner/Inner.sublime-syntax
                - match: ':'
                  push: scope:source.inner#words
            """);

        string[] runs = HighlightingTestSyntax.ParseWith(new LinkedSyntaxSet([inner, outer]), outer, "<1>[2]:a;\n");

        HighlightingTestSyntax.AssertRuns(
            new[] { "<=source.t", "1=source.t source.inner number", ">[=source.t", "2=source.t source.inner number", "]:=source.t", "a=source.t word", ";\\n=source.t" },
            runs);
    }

    [TestMethod]
    [DataRow("push: scope:source.absent")]
    [DataRow("embed: scope:source.absent\n      escape: $")]
    public void ParseLine_ReferenceToASyntaxTheSetDoesNotHold_LeavesItsTextUnmarked(string operation)
    {
        SyntaxDefinition syntax = HighlightingTestSyntax.Load($"""
              main:
                - match: x
                  scope: word
                  {operation}
            """);

        string[] runs = HighlightingTestSyntax.ParseWith(new LinkedSyntaxSet([syntax]), syntax, "xy;\n");

        Assert.AreEqual("x=source.t word", runs[0]);
        Assert.StartsWith("y;", runs[1]);
        Assert.EndsWith("=source.t", runs[1]);
    }

    [TestMethod]
    public void ParseLine_PushOfAContextThatDoesNotExist_Throws()
    {
        SyntaxDefinition syntax = HighlightingTestSyntax.Load("""
              main:
                - match: x
                  push: absent
            """);
        SyntaxLineParser parser = new(new LinkedSyntaxSet([syntax]), syntax);

        Assert.ThrowsExactly<SyntaxHighlightingException>(() => parser.ParseLine("x\n"));
    }

    [TestMethod]
    public void ParseLine_BlockComment_StaysOpenAcrossLinesUntilItCloses()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: '/\*'
                  scope: punctuation.definition.comment.begin
                  push: block
              block:
                - meta_scope: comment.block
                - match: '\*/'
                  pop: true
            """, "a /* b\n", "c\n", "d */ e\n");

        HighlightingTestSyntax.AssertRuns(
            new[]
            {
                "a =source.t", "/*=source.t comment.block punctuation.definition.comment.begin", " b\\n=source.t comment.block",
                "c\\n=source.t comment.block", "d */=source.t comment.block", " e\\n=source.t",
            },
            runs);
    }

    [TestMethod]
    public void ParseLine_Backreference_EndsTheContextOnlyAtTheEscapedTextThePushCaptured()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: '<<([\w.]+)(-)?'
                  push: heredoc
              heredoc:
                - meta_scope: string.heredoc
                - match: '^\1\2\s*$'
                  pop: true
            """, "<<A.B\n", "AxB\n", "A.B\n", "x\n");

        HighlightingTestSyntax.AssertRuns(
            new[] { "<<A.B\\n=source.t string.heredoc", "AxB\\n=source.t string.heredoc", "A.B\\n=source.t string.heredoc", "x\\n=source.t" },
            runs);
    }

    [TestMethod]
    public void ParseLine_ClearScopes_SetsScopesAsideWhileTheContextIsOnTheStack()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: '<'
                  push: tag
              tag:
                - meta_scope: meta.tag
                - match: '"'
                  push: str
                - match: '='
                  set: value
                - match: '>'
                  pop: true
              str:
                - clear_scopes: 1
                - meta_scope: string
                - match: '"'
                  pop: true
              value:
                - clear_scopes: true
                - meta_scope: value
                - match: ':'
                  set: other
                - match: ';'
                  pop: true
              other:
                - meta_scope: other
                - match: ';'
                  pop: true
            """, "<\"x\">\n", "<=v;\n", "<=a:b;\n");

        HighlightingTestSyntax.AssertRuns(
            new[]
            {
                "<=source.t meta.tag", "\"x\"=source.t string", ">=source.t meta.tag", "\\n=source.t",
                "<=source.t meta.tag", "==source.t meta.tag value", "v;=value", "\\n=source.t",
                "<=source.t meta.tag", "==source.t meta.tag value", "a=value", ":=value source.t other", "b;=value other", "\\n=value",
            },
            runs);
    }

    [TestMethod]
    public void ParseLine_SetFromAContextWithoutMetaScopes_RepushesOnlyWhenTheTargetClearsOrHasMetaContentScope()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: '&'
                  push: plain
              plain:
                - match: '~'
                  set: cleared
                - match: '!'
                  set: bare
              cleared:
                - clear_scopes: 1
                - meta_scope: c
                - match: ';'
                  pop: true
              bare:
                - match: ';'
                  pop: true
            """, "&~x;&!y;\n");

        HighlightingTestSyntax.AssertRuns(new[] { "&=source.t", "~=source.t c", "x;=c", "&!y;\\n=source.t" }, runs);
    }

    [TestMethod]
    public void ParseLine_PopOfTwo_RemovesOneContextAsSyntectDoes()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: '\['
                  push: [outer, inner]
              outer:
                - meta_scope: meta.outer
                  meta_content_scope: content.outer
                - match: '\]'
                  pop: true
              inner:
                - meta_scope: meta.inner
                - match: '\]\]'
                  pop: 2
            """, "[x]]y\n");

        HighlightingTestSyntax.AssertRuns(
            new[] { "[=source.t meta.outer meta.inner", "x]]=source.t meta.outer content.outer meta.inner", "y\\n=source.t meta.outer content.outer" },
            runs);
    }

    [TestMethod]
    public void ParseLine_PopOutOfMain_KeepsTheSyntaxScopeAndStartsMainAgain()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - meta_scope: meta.main
                  meta_content_scope: content.main
                - match: x
                  pop: true
            """, "xy\n");

        HighlightingTestSyntax.AssertRuns(new[] { "x=source.t meta.main", "y\\n=source.t meta.main content.main" }, runs);
    }

    [TestMethod]
    public void ParseLine_SetOutOfMain_KeepsTheSyntaxScope()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: x
                  set: next
              next:
                - match: y
                  scope: why
            """, "xy\n", "y");

        HighlightingTestSyntax.AssertRuns(new[] { "x=source.t", "y=source.t why", "\\n=source.t", "y=source.t why" }, runs);
    }

    [TestMethod]
    public void ParseLine_PushOfMain_GivesItsTextTheSyntaxScopeAgain()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - meta_content_scope: content
                - match: \(
                  push: main
                - match: \)
                  pop: true
            """, "(a)b");

        HighlightingTestSyntax.AssertRuns(new[] { "(=source.t content", "a=source.t content source.t content", ")b=source.t content" }, runs);
    }

    [TestMethod]
    public void ParseLine_BackreferenceInAPatternThatDoesNotPop_NamesTheGroupOfItsOwnPattern()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: \{(z)
                  push: inside
              inside:
                - include: words
              words:
                - match: ([a-z])\1
                  scope: double
                - match: \1\}
                  pop: true
            """, "{zaaz}aa\n");

        HighlightingTestSyntax.AssertRuns(new[] { "{z=source.t", "aa=source.t double", "z}aa\\n=source.t" }, runs);
    }

    [TestMethod]
    public void ParseLine_CaptureInsideALookahead_GivesNoScope()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: (a)(?=(b))
                  captures:
                    1: first
                    2: second
            """, "ab\n");

        HighlightingTestSyntax.AssertRuns(new[] { "a=source.t first", "b\\n=source.t" }, runs);
    }

    [TestMethod]
    public void ParseLine_PopThatWouldLoop_GivesWayToALaterPatternAtTheSamePlace()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: (?=x)
                  push: look
              look:
                - match: (?=x)
                  pop: true
                - match: x
                  scope: ex
            """, "xy\n");

        HighlightingTestSyntax.AssertRuns(new[] { "x=source.t ex", "y\\n=source.t" }, runs);
    }

    [TestMethod]
    public void ParseLine_ContextsThatSetEachOtherWithoutConsuming_GoOnPastTheNextCharacterInsteadOfLooping()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: (?=x)
                  push: first
              first:
                - include: words
                - match: (?=x)
                  set: second
              second:
                - include: words
                - match: (?=x)
                  set: first
              words:
                - match: y
                  scope: why
            """, "xy\n", "xxy");

        Assert.AreEqual("y=source.t why", runs[1]);
        Assert.AreEqual("y=source.t why", runs[^1]);
    }

    [TestMethod]
    public void ParseLine_UnpairedSurrogatesAndReplacementCharacters_KeepEveryCharacter()
    {
        string line = "a\uD83Dx\uDE00\uFFFD\0b\n";

        IReadOnlyList<ScopeStackChange> changes = ParserOf("""
              main:
                - match: \w
                  scope: word
            """).ParseLine(line);

        Assert.IsTrue(changes.All(change => change.Index >= 0 && change.Index <= line.Length));
        Assert.AreEqual(line, string.Concat(ScopedTextSplitter.Split(line, changes, new ScopeStack()).Select(run => run.Text)));
    }

    [TestMethod]
    public void ParseLine_PushesPastTheDeepestStack_LeaveTheRestOfTheLineUnmarkedAndTheNextLineInTheSameContext()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: \(
                  scope: open
                  push: main
                - match: x
                  scope: ex
            """, new string('(', 150) + "\n", "x(\n");

        Assert.AreEqual(98, runs.Count(run => run.EndsWith("open", StringComparison.Ordinal)));
        Assert.StartsWith(new string('(', 52), runs[98]);
        Assert.EndsWith("ex", runs[99]);
        Assert.StartsWith("(\\n=", runs[100]);
    }

    [TestMethod]
    public void ParseLine_PushFoundBeforeTheStackGrewTooDeep_EndsTheLineToo()
    {
        const string Contexts = """
              main:
                - match: \[
                  push: main
                - match: \(
                  push: main
                - match: x
                  scope: ex
            """;

        string[] deep = HighlightingTestSyntax.Parse(Contexts, new string('(', 98) + "x[\n");
        string[] shallow = HighlightingTestSyntax.Parse(Contexts, new string('(', 97) + "x[\n");

        Assert.IsFalse(deep.Any(run => run.EndsWith(" ex", StringComparison.Ordinal)));
        Assert.IsTrue(shallow.Any(run => run.EndsWith(" ex", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void ParseLine_VeryLongLine_IsParsedToItsEnd()
    {
        IReadOnlyList<ScopeStackChange> changes = ParserOf("""
              main:
                - match: x
                  scope: ex
            """).ParseLine(new string('x', 100_000));

        Assert.AreEqual(new ScopeStackChange(100_000, new PopScopesOperation(1)), changes[^1]);
    }

    [TestMethod]
    public void ParseLine_NonConsumingPopAfterNonConsumingPush_AdvancesOneCharacterInsteadOfLooping()
    {
        const string Contexts = """
              main:
                - match: '(?=[x😀])'
                  push: look
              look:
                - meta_scope: look
                - match: ''
                  pop: true
            """;

        HighlightingTestSyntax.AssertRuns(new[] { "x=source.t look", "y\\n=source.t" }, HighlightingTestSyntax.Parse(Contexts, "xy\n"));
        HighlightingTestSyntax.AssertRuns(new[] { "😀=source.t look", "z\\n=source.t" }, HighlightingTestSyntax.Parse(Contexts, "😀z\n"));
        HighlightingTestSyntax.AssertRuns(new[] { "x=source.t look" }, HighlightingTestSyntax.Parse(Contexts, "x"));
    }

    [TestMethod]
    public void ParseLine_EmptyMatchWithoutOperation_IsNeverChosen()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: 'q*'
                  scope: q
            """, "aq\n");

        HighlightingTestSyntax.AssertRuns(new[] { "aq\\n=source.t" }, runs);
    }

    [TestMethod]
    public void ParseLine_InlineContexts_ArePushedLikeNamedOnes()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - match: '\('
                  push:
                    - meta_scope: group
                    - match: '\)'
                      pop: true
            """, "a(b)c\n");

        HighlightingTestSyntax.AssertRuns(new[] { "a=source.t", "(b)=source.t group", "c\\n=source.t" }, runs);
    }
}
