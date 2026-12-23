namespace Snip.Bat.Syntax.Definitions;

[TestClass]
public sealed class SyntaxDefinitionLoaderTests
{
    private const string EveryKey = """
        %YAML 1.2
        ---
        name: Test Language
        file_extensions: [test, tst]
        first_line_match: ^#!.*\b{{shell}}\b
        scope: source.test
        hidden: true
        variables:
          shell: test(?:sh)?
          identifier: '{{letter}}\w*'
          letter: '[A-Za-z_]'
        contexts:
          prototype:
            - include: comments
          main:
            - meta_scope: meta.main
              meta_content_scope: meta.content.main
            - meta_include_prototype: false
            - clear_scopes: 2
            - match: '\b(if)\s+({{identifier}})'
              scope: keyword.control.test
              captures:
                1: keyword.control.if.test
                2: variable.other.test entity.name.test
              push: block
            - match: \{
              set: [block, comments]
            - match: \}
              pop: true
            - match: <<<
              push:
                - meta_scope: string.heredoc.test
                - match: '>>>'
                  pop: 2
            - match: '```'
              embed: scope:source.other#strings
              embed_scope: meta.embedded.test
              escape: '```'
              escape_captures:
                0: punctuation.definition.end.test
              with_prototype:
                - match: x
            - include: scope:source.c
            - include: Packages/C/C.sublime-syntax#strings
            - include: Other.sublime-syntax
          comments:
            - clear_scopes: true
            - match: '#.*$'
              scope: comment.line.test
          block:
            - match: a
              push: [[{match: b}], [{match: c}]]
            - match: d
              set: []
            - match: e
              push: c
        """;

    private static SyntaxDefinition Load(string text) => SyntaxDefinitionLoader.Load(text, "fallback");

    private static SyntaxDefinitionException LoadFails(string text)
        => Assert.ThrowsExactly<SyntaxDefinitionException>(() => Load(text));

    private static string Minimal(string contextsBody) => "scope: source.x\ncontexts:\n  main:\n" + contextsBody;

    [TestMethod]
    public void Load_DefinitionUsingEveryKey_ReadsTheTopLevelKeys()
    {
        SyntaxDefinition definition = Load(EveryKey);

        Assert.AreEqual("Test Language", definition.Name);
        Assert.AreEqual("source.test", definition.Scope);
        CollectionAssert.AreEqual(new[] { "test", "tst" }, definition.FileExtensions.ToArray());
        Assert.AreEqual(@"^#!.*\btest(?:sh)?\b", definition.FirstLineMatch!.Source);
        Assert.IsTrue(definition.FirstLineMatch.Regex.IsMatch("#!/usr/bin/env testsh"));
        Assert.IsTrue(definition.Hidden);
        Assert.AreEqual("{{letter}}\\w*", definition.Variables["identifier"]);
        CollectionAssert.AreEquivalent(new[] { "prototype", "main", "comments", "block" }, definition.Contexts.Keys.ToArray());
    }

    [TestMethod]
    public void Load_DefinitionUsingEveryKey_ReadsTheMetaKeys()
    {
        SyntaxDefinition definition = Load(EveryKey);

        SyntaxContext main = definition.Contexts["main"];
        CollectionAssert.AreEqual(new[] { "meta.main" }, main.MetaScope.ToArray());
        CollectionAssert.AreEqual(new[] { "meta.content.main" }, main.MetaContentScope.ToArray());
        Assert.IsFalse(main.MetaIncludePrototype);
        Assert.AreEqual(2, main.ClearScopes);
        Assert.IsFalse(main.ClearsAllScopes);
        Assert.IsTrue(definition.Contexts["comments"].ClearsAllScopes);
        Assert.IsTrue(definition.Contexts["comments"].MetaIncludePrototype);
        Assert.IsEmpty(definition.Contexts["block"].MetaScope);
    }

    [TestMethod]
    public void Load_DefinitionUsingEveryKey_ReadsMatchScopeCapturesAndPush()
    {
        SyntaxDefinition definition = Load(EveryKey);

        MatchPattern match = (MatchPattern)definition.Contexts["main"].Patterns[0];
        Assert.AreEqual(@"\b(if)\s+([A-Za-z_]\w*)", match.Regex.Source);
        Assert.AreEqual(@"\b(if)\s+([A-Za-z_]\w*)", match.Regex.ToString());
        CollectionAssert.AreEqual(new[] { "keyword.control.test" }, match.Scope.ToArray());
        CollectionAssert.AreEqual(new[] { "variable.other.test", "entity.name.test" }, match.Captures[2].ToArray());
        Assert.AreEqual(new NamedContextReference("block"), ((PushOperation)match.Operation!).Contexts.Single());
        Assert.IsNull(match.WithPrototype);
        Assert.AreEqual(20, match.Line);
    }

    [TestMethod]
    public void Load_DefinitionUsingEveryKey_ReadsSetPopAndInlinePush()
    {
        IReadOnlyList<ContextPattern> patterns = Load(EveryKey).Contexts["main"].Patterns;

        SetOperation set = (SetOperation)((MatchPattern)patterns[1]).Operation!;
        CollectionAssert.AreEqual(new ContextReference[] { new NamedContextReference("block"), new NamedContextReference("comments") }, set.Contexts.ToArray());
        Assert.AreEqual(new PopOperation(), ((MatchPattern)patterns[2]).Operation);
        PushOperation push = (PushOperation)((MatchPattern)patterns[3]).Operation!;
        SyntaxContext inline = ((InlineContextReference)push.Contexts.Single()).Context;
        CollectionAssert.AreEqual(new[] { "string.heredoc.test" }, inline.MetaScope.ToArray());
        Assert.AreEqual(new PopOperation(), ((MatchPattern)inline.Patterns[0]).Operation);
    }

    [TestMethod]
    public void Load_DefinitionUsingEveryKey_ReadsEmbedAndWithPrototype()
    {
        MatchPattern match = (MatchPattern)Load(EveryKey).Contexts["main"].Patterns[4];

        EmbedOperation embed = (EmbedOperation)match.Operation!;
        Assert.AreEqual(new ScopeContextReference("source.other", "strings"), embed.Context);
        CollectionAssert.AreEqual(new[] { "meta.embedded.test" }, embed.EmbedScope.ToArray());
        Assert.AreEqual("```", embed.Escape.Source);
        CollectionAssert.AreEqual(new[] { "punctuation.definition.end.test" }, embed.EscapeCaptures[0].ToArray());
        Assert.HasCount(1, match.WithPrototype!.Patterns);
    }

    [TestMethod]
    public void Load_DefinitionUsingEveryKey_ReadsIncludeReferences()
    {
        IReadOnlyList<ContextPattern> patterns = Load(EveryKey).Contexts["main"].Patterns;

        Assert.AreEqual(new ScopeContextReference("source.c", null), ((IncludePattern)patterns[5]).Context);
        Assert.AreEqual(new FileContextReference("C", "strings"), ((IncludePattern)patterns[6]).Context);
        Assert.AreEqual(new FileContextReference("Other", null), ((IncludePattern)patterns[7]).Context);
        Assert.AreEqual(new NamedContextReference("comments"), ((IncludePattern)Load(EveryKey).Contexts["prototype"].Patterns[0]).Context);
    }

    [TestMethod]
    public void Load_DefinitionUsingEveryKey_ReadsReferenceListsAndEmptyContexts()
    {
        IReadOnlyList<ContextPattern> block = Load(EveryKey).Contexts["block"].Patterns;

        PushOperation pushTwo = (PushOperation)((MatchPattern)block[0]).Operation!;
        Assert.HasCount(2, pushTwo.Contexts);
        Assert.AreEqual("c", ((MatchPattern)((InlineContextReference)pushTwo.Contexts[1]).Context.Patterns[0]).Regex.Source);
        SetOperation setEmpty = (SetOperation)((MatchPattern)block[1]).Operation!;
        Assert.IsEmpty(((InlineContextReference)setEmpty.Contexts.Single()).Context.Patterns);
        PushOperation pushEmpty = (PushOperation)((MatchPattern)block[2]).Operation!;
        Assert.AreEqual(new NamedContextReference("c"), pushEmpty.Contexts.Single());
    }

    [TestMethod]
    public void Load_NoNameKey_TakesTheFallbackNameAndDefaults()
    {
        SyntaxDefinition definition = Load(Minimal("    - match: a\n"));

        Assert.AreEqual("fallback", definition.Name);
        Assert.IsEmpty(definition.FileExtensions);
        Assert.IsNull(definition.FirstLineMatch);
        Assert.IsFalse(definition.Hidden);
        Assert.IsEmpty(definition.Variables);
        MatchPattern match = (MatchPattern)definition.Contexts["main"].Patterns[0];
        Assert.IsEmpty(match.Scope);
        Assert.IsEmpty(match.Captures);
        Assert.IsNull(match.Operation);
    }

    [TestMethod]
    [DataRow("keyword.control.vpath.makefile")]
    [DataRow("[b]")]
    public void Load_CapturesNotAMapping_IgnoresThemAsSyntectDoes(string captures)
    {
        SyntaxDefinition definition = Load(Minimal($"    - match: a\n      captures: {captures}\n"));

        Assert.IsEmpty(((MatchPattern)definition.Contexts["main"].Patterns[0]).Captures);
    }

    [TestMethod]
    public void Load_HiddenFileExtensions_FollowTheFileExtensionsAsSyntectAppendsThem()
    {
        SyntaxDefinition definition = Load("file_extensions: [Dockerfile]\nhidden_file_extensions: [.Dockerfile]\n" + Minimal("    - match: a\n"));

        CollectionAssert.AreEqual(new[] { "Dockerfile", ".Dockerfile" }, definition.FileExtensions.ToArray());
    }

    [TestMethod]
    public void Load_HiddenFalse_IsNotHidden()
    {
        Assert.IsFalse(Load("hidden: false\n" + Minimal("    - match: a\n")).Hidden);
    }

    [TestMethod]
    [DataRow("- a\n", 1, "a syntax definition must be a mapping")]
    [DataRow("name: x\ncontexts:\n  main: []\n", 1, "the syntax definition has no 'scope' key")]
    [DataRow("scope: [a]\ncontexts:\n  main: []\n", 1, "'scope' must be a string")]
    [DataRow("scope: a\n", 1, "the syntax definition has no 'contexts' key")]
    [DataRow("scope: a\ncontexts: x\n", 2, "'contexts' must be a mapping")]
    [DataRow("scope: a\ncontexts:\n  other: []\n", 3, "the contexts have no 'main' context")]
    [DataRow("scope: a\nname: [x]\ncontexts:\n  main: []\n", 2, "'name' must be a string")]
    [DataRow("scope: a\nhidden: yes\ncontexts:\n  main: []\n", 2, "'hidden' must be true or false")]
    [DataRow("scope: a\nfile_extensions: x\ncontexts:\n  main: []\n", 2, "'file_extensions' must be a sequence")]
    [DataRow("scope: a\nfile_extensions: [[x]]\ncontexts:\n  main: []\n", 2, "a file extension must be a string")]
    [DataRow("scope: a\nvariables: [x]\ncontexts:\n  main: []\n", 2, "'variables' must be a mapping")]
    [DataRow("scope: a\nvariables:\n  v: [x]\ncontexts:\n  main: []\n", 3, "the variable 'v' must be a string")]
    [DataRow("scope: a\nfirst_line_match: '{{nope}}'\ncontexts:\n  main: []\n", 2, "the pattern uses the undefined variable 'nope'")]
    [DataRow("scope: a\nvariables:\n  v: 'a{{w}}'\n  w: '{{v}}'\ncontexts:\n  main:\n    - match: '{{v}}'\n", 7, "the variable 'v' refers to itself")]
    public void Load_MalformedTopLevel_FailsNamingTheLine(string text, int line, string problem)
    {
        SyntaxDefinitionException exception = LoadFails(text);

        Assert.AreEqual($"line {line}: {problem}", exception.Message);
    }

    [TestMethod]
    [DataRow("    match: a\n", 4, "a context must be a sequence")]
    [DataRow("    - a\n", 4, "a context item must be a mapping")]
    [DataRow("    - scope: a\n", 4, "a context item needs 'match', 'include' or a meta key")]
    [DataRow("    - match: [a]\n", 4, "'match' must be a string")]
    [DataRow("    - include: [a]\n", 4, "'include' must be a string")]
    [DataRow("    - match: a\n      scope: [b]\n", 5, "'scope' must be a string")]
    [DataRow("    - match: a\n      captures:\n        x: b\n", 6, "'captures' has 'x' where a capture group number belongs")]
    [DataRow("    - meta_include_prototype: maybe\n", 4, "'meta_include_prototype' must be true or false")]
    [DataRow("    - clear_scopes: all\n", 4, "'clear_scopes' must be true or a whole number")]
    [DataRow("    - match: a\n      push: {x: y}\n", 5, "a context reference must be a name or a sequence of items")]
    [DataRow("    - match: a\n      push: [[]]\n", 5, "a context item must be a mapping")]
    [DataRow("    - match: a\n      embed: b\n", 4, "'embed' needs an 'escape' pattern")]
    public void Load_MalformedContext_FailsNamingTheLine(string body, int line, string problem)
    {
        SyntaxDefinitionException exception = LoadFails(Minimal(body));

        Assert.AreEqual($"line {line}: {problem}", exception.Message);
    }

    [TestMethod]
    [DataRow("true")]
    [DataRow("false")]
    [DataRow("3")]
    public void Load_PopWithAnyValue_PopsAndWinsOverPush(string value)
    {
        SyntaxDefinition definition = Load(Minimal($"    - match: a\n      pop: {value}\n      push: b\n"));

        Assert.AreEqual(new PopOperation(), ((MatchPattern)definition.Contexts["main"].Patterns[0]).Operation);
    }

    [TestMethod]
    [DataRow(@"(?=(a))(b)", "0 2")]
    [DataRow(@"(?<!(a)(?:(b)))(c)", "0 3")]
    [DataRow(@"(?!((a))|x)(\()([](])", "0 3 4")]
    [DataRow(@"(?<name>a)(b)", "0 1")]
    [DataRow(@")(a)", "0 1")]
    [DataRow(@"(a)[", "0 1")]
    public void Load_CapturesInsideALookaround_AreLeftOut(string pattern, string expected)
    {
        string captures = "{0: s, 1: s, 2: s, 3: s, 4: s}";
        SyntaxDefinition definition = Load(Minimal($"    - match: '{pattern}'\n      captures: {captures}\n    - match: x\n      embed: b\n      escape: '{pattern}'\n      escape_captures: {captures}\n"));

        MatchPattern[] patterns = [.. definition.Contexts["main"].Patterns.Cast<MatchPattern>()];
        Assert.AreEqual(expected, string.Join(' ', patterns[0].Captures.Keys));
        Assert.AreEqual(expected, string.Join(' ', ((EmbedOperation)patterns[1].Operation!).EscapeCaptures.Keys));
    }

    [TestMethod]
    public void Load_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SyntaxDefinitionLoader.Load(null!, "x"));
        Assert.ThrowsExactly<ArgumentNullException>(() => SyntaxDefinitionLoader.Load("scope: a", null!));
    }
}
