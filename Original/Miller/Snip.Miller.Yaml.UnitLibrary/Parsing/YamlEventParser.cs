// Ported to C# from parserc.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
using Snip.Miller.Yaml.Nodes;
using Snip.Miller.Yaml.Scanning;

namespace Snip.Miller.Yaml.Parsing;

/// <summary>
/// Turns tokens into events. What to expect after each open collection is kept in a list of steps, not on the call
/// stack, so depth costs only memory.
/// </summary>
internal sealed class YamlEventParser
{
    private readonly YamlScanner scanner;
    private readonly YamlTagHandles tagHandles = new();

    // What to do when the current node ends, innermost last.
    private readonly Stack<Func<YamlEvent>> outerSteps = new();

    // Where each open collection starts, for messages.
    private readonly Stack<YamlMark> collectionStarts = new();
    private Func<YamlEvent> step;

    public YamlEventParser(YamlScanner scanner)
    {
        this.scanner = scanner;
        this.step = this.ParseStreamStart;
    }

    private YamlToken Current => this.scanner.Peek();

    /// <summary>Gives the next event. Do not call it after <see cref="YamlEventKind.StreamEnd"/>.</summary>
    public YamlEvent Next() => this.step();

    private static YamlEvent EmptyScalar(YamlMark mark) => new(YamlEventKind.Scalar, mark.Line + 1);

    private YamlToken TakeAndPeek()
    {
        this.scanner.Take();
        return this.Current;
    }

    private YamlEvent ParseStreamStart()
    {
        this.TakeAndPeek();
        return this.ParseDocumentStart(isFirst: true);
    }

    private YamlEvent ParseNextDocumentStart()
    {
        while (this.Current.Kind == YamlTokenKind.DocumentEnd)
        {
            this.scanner.Take();
        }

        return this.ParseDocumentStart(isFirst: false);
    }

    private YamlEvent ParseDocumentStart(bool isFirst)
    {
        YamlToken token = this.Current;
        YamlEvent start = new(YamlEventKind.DocumentStart, token.Start.Line + 1);
        if (token.Kind == YamlTokenKind.StreamEnd)
        {
            return start with { Kind = YamlEventKind.StreamEnd };
        }

        bool startsWithoutMarker = isFirst
            && token.Kind is not (YamlTokenKind.VersionDirective or YamlTokenKind.TagDirective or YamlTokenKind.DocumentStart);
        this.outerSteps.Push(this.ParseDocumentEnd);
        this.ParseDirectives();
        if (startsWithoutMarker)
        {
            this.step = this.ParseBlockNode;
            return start;
        }

        if (this.Current.Kind != YamlTokenKind.DocumentStart)
        {
            throw YamlException.FromParser(default, this.Current.Start, "did not find expected <document start>");
        }

        this.step = this.ParseDocumentContent;
        this.scanner.Take();
        return start;
    }

    private void ParseDirectives()
    {
        bool hasVersion = false;
        for (YamlToken token = this.Current; token.Kind is YamlTokenKind.VersionDirective or YamlTokenKind.TagDirective; token = this.TakeAndPeek())
        {
            if (token.Kind == YamlTokenKind.TagDirective)
            {
                this.tagHandles.Add(token);
                continue;
            }

            if (hasVersion)
            {
                throw YamlException.FromParser(default, token.Start, "found duplicate %YAML directive");
            }

            if (!token.IsVersionOneOne)
            {
                throw YamlException.FromParser(default, token.Start, "found incompatible YAML document");
            }

            hasVersion = true;
        }

        this.tagHandles.AddDefaults();
    }

    private YamlEvent ParseDocumentContent()
    {
        YamlToken token = this.Current;
        if (token.Kind is YamlTokenKind.VersionDirective or YamlTokenKind.TagDirective or YamlTokenKind.DocumentStart
            or YamlTokenKind.DocumentEnd or YamlTokenKind.StreamEnd)
        {
            this.step = this.outerSteps.Pop();
            return EmptyScalar(token.Start);
        }

        return this.ParseBlockNode();
    }

    private YamlEvent ParseDocumentEnd()
    {
        YamlToken token = this.Current;
        if (token.Kind == YamlTokenKind.DocumentEnd)
        {
            this.scanner.Take();
        }

        this.tagHandles.Clear();
        this.step = this.ParseNextDocumentStart;
        return new YamlEvent(YamlEventKind.DocumentEnd, token.Start.Line + 1);
    }

    private YamlEvent ParseBlockNode() => this.ParseNode(NodePlace.Block);

    private YamlEvent ParseNodeThen(NodePlace place, Func<YamlEvent> next)
    {
        this.outerSteps.Push(next);
        return this.ParseNode(place);
    }

    private YamlEvent EmptyScalarThen(YamlMark mark, Func<YamlEvent> next)
    {
        this.step = next;
        return EmptyScalar(mark);
    }

    private YamlEvent ParseNode(NodePlace place)
    {
        YamlToken token = this.Current;
        if (token.Kind == YamlTokenKind.Alias)
        {
            this.step = this.outerSteps.Pop();
            this.scanner.Take();
            return new YamlEvent(YamlEventKind.Alias, token.Start.Line + 1) { Value = token.Value };
        }

        YamlMark start = token.Start;
        (YamlToken? anchor, YamlToken? tag) = this.ParseProperties();

        // Read before the tag is looked up: an error in the text ahead is the one the library reports.
        YamlToken content = this.Current;
        YamlEvent empty = EmptyScalar(start) with
        {
            Anchor = anchor?.Value,
            Tag = tag is null ? null : this.tagHandles.Resolve(tag, start),
        };
        return this.ParseContent(content, place, empty) ?? this.ParseMissingContent(empty, hasProperties: anchor is not null || tag is not null, start);
    }

    /// <summary>Takes a tag and an anchor, in either order.</summary>
    private (YamlToken? Anchor, YamlToken? Tag) ParseProperties()
    {
        YamlToken? anchor = this.TakeIf(YamlTokenKind.Anchor);
        YamlToken? tag = this.TakeIf(YamlTokenKind.Tag);
        return (anchor ?? (tag is null ? null : this.TakeIf(YamlTokenKind.Anchor)), tag);
    }

    private YamlToken? TakeIf(YamlTokenKind kind)
    {
        YamlToken token = this.Current;
        if (token.Kind != kind)
        {
            return null;
        }

        this.scanner.Take();
        return token;
    }

    private YamlEvent? ParseContent(YamlToken token, NodePlace place, YamlEvent node) =>
        token.Kind switch
        {
            YamlTokenKind.Scalar => this.ParseScalar(token, node),
            YamlTokenKind.FlowSequenceStart => this.OpenCollection(node, YamlEventKind.SequenceStart, YamlCollectionStyle.Flow, this.ParseFirstFlowSequenceEntry),
            YamlTokenKind.FlowMappingStart => this.OpenCollection(node, YamlEventKind.MappingStart, YamlCollectionStyle.Flow, this.ParseFirstFlowMappingKey),
            _ => place == NodePlace.Flow ? null : this.ParseBlockCollection(token, place, node),
        };

    private YamlEvent? ParseBlockCollection(YamlToken token, NodePlace place, YamlEvent node) =>
        token.Kind switch
        {
            YamlTokenKind.BlockSequenceStart => this.OpenCollection(node, YamlEventKind.SequenceStart, YamlCollectionStyle.Block, this.ParseFirstBlockSequenceEntry),
            YamlTokenKind.BlockMappingStart => this.OpenCollection(node, YamlEventKind.MappingStart, YamlCollectionStyle.Block, this.ParseFirstBlockMappingKey),
            YamlTokenKind.BlockEntry when place == NodePlace.BlockMapping => this.OpenCollection(node, YamlEventKind.SequenceStart, YamlCollectionStyle.Block, this.ParseIndentlessSequenceEntry),
            _ => null,
        };

    private YamlEvent ParseScalar(YamlToken token, YamlEvent node)
    {
        this.step = this.outerSteps.Pop();
        this.scanner.Take();
        return node with { Value = token.Value, ScalarStyle = token.Style };
    }

    private YamlEvent OpenCollection(YamlEvent node, YamlEventKind kind, YamlCollectionStyle style, Func<YamlEvent> first)
    {
        this.step = first;
        return node with { Kind = kind, CollectionStyle = style };
    }

    private YamlEvent ParseMissingContent(YamlEvent empty, bool hasProperties, YamlMark start)
    {
        if (!hasProperties)
        {
            throw YamlException.FromParser(start, this.Current.Start, "did not find expected node content");
        }

        this.step = this.outerSteps.Pop();
        return empty;
    }

    /// <summary>Steps over the token that opens a collection, and keeps its place.</summary>
    private void EnterCollection()
    {
        this.collectionStarts.Push(this.Current.Start);
        this.scanner.Take();
    }

    /// <summary>Steps over the token that ends a collection.</summary>
    private YamlEvent LeaveCollection()
    {
        YamlToken end = this.Current;
        this.step = this.outerSteps.Pop();
        this.collectionStarts.Pop();
        this.scanner.Take();
        return new YamlEvent(YamlEventKind.CollectionEnd, end.Start.Line + 1);
    }

    private YamlException UnexpectedInCollection(string problem) => YamlException.FromParser(this.collectionStarts.Peek(), this.Current.Start, problem);

    private YamlEvent ParseFirstBlockSequenceEntry()
    {
        this.EnterCollection();
        return this.ParseBlockSequenceEntry();
    }

    private YamlEvent ParseBlockSequenceEntry()
    {
        YamlToken token = this.Current;
        return token.Kind switch
        {
            YamlTokenKind.BlockEntry => this.TakeAndPeek().Kind is YamlTokenKind.BlockEntry or YamlTokenKind.BlockEnd
                ? this.EmptyScalarThen(token.Start, this.ParseBlockSequenceEntry)
                : this.ParseNodeThen(NodePlace.Block, this.ParseBlockSequenceEntry),
            YamlTokenKind.BlockEnd => this.LeaveCollection(),
            _ => throw this.UnexpectedInCollection("did not find expected '-' indicator"),
        };
    }

    /// <summary>Parses the entries of a sequence that is a mapping's value and is indented no further than its key.</summary>
    private YamlEvent ParseIndentlessSequenceEntry()
    {
        YamlToken token = this.Current;
        if (token.Kind != YamlTokenKind.BlockEntry)
        {
            this.step = this.outerSteps.Pop();
            return new YamlEvent(YamlEventKind.CollectionEnd, token.Start.Line + 1);
        }

        return this.TakeAndPeek().Kind is YamlTokenKind.BlockEntry or YamlTokenKind.Key or YamlTokenKind.Value or YamlTokenKind.BlockEnd
            ? this.EmptyScalarThen(token.Start, this.ParseIndentlessSequenceEntry)
            : this.ParseNodeThen(NodePlace.Block, this.ParseIndentlessSequenceEntry);
    }

    private YamlEvent ParseFirstBlockMappingKey()
    {
        this.EnterCollection();
        return this.ParseBlockMappingKey();
    }

    private YamlEvent ParseBlockMappingKey()
    {
        YamlToken token = this.Current;
        return token.Kind switch
        {
            YamlTokenKind.Key => this.ParseBlockMappingNode(token, this.ParseBlockMappingValue),
            YamlTokenKind.BlockEnd => this.LeaveCollection(),
            _ => throw this.UnexpectedInCollection("did not find expected key"),
        };
    }

    private YamlEvent ParseBlockMappingValue()
    {
        YamlToken token = this.Current;
        return token.Kind == YamlTokenKind.Value
            ? this.ParseBlockMappingNode(token, this.ParseBlockMappingKey)
            : this.EmptyScalarThen(token.Start, this.ParseBlockMappingKey);
    }

    private YamlEvent ParseBlockMappingNode(YamlToken indicator, Func<YamlEvent> next) =>
        this.TakeAndPeek().Kind is YamlTokenKind.Key or YamlTokenKind.Value or YamlTokenKind.BlockEnd
            ? this.EmptyScalarThen(indicator.Start, next)
            : this.ParseNodeThen(NodePlace.BlockMapping, next);

    private YamlEvent ParseFirstFlowSequenceEntry()
    {
        this.EnterCollection();
        return this.ParseFlowSequenceEntryAfterComma();
    }

    private YamlEvent ParseFlowSequenceEntry()
    {
        this.TakeComma(YamlTokenKind.FlowSequenceEnd, "did not find expected ',' or ']'");
        return this.ParseFlowSequenceEntryAfterComma();
    }

    private void TakeComma(YamlTokenKind end, string problem)
    {
        if (this.Current.Kind == YamlTokenKind.FlowEntry)
        {
            this.scanner.Take();
        }
        else if (this.Current.Kind != end)
        {
            throw this.UnexpectedInCollection(problem);
        }
    }

    private YamlEvent ParseFlowSequenceEntryAfterComma()
    {
        YamlToken token = this.Current;
        switch (token.Kind)
        {
            case YamlTokenKind.FlowSequenceEnd:
                return this.LeaveCollection();
            case YamlTokenKind.Key:
                this.scanner.Take();
                return this.OpenCollection(EmptyScalar(token.Start), YamlEventKind.MappingStart, YamlCollectionStyle.Flow, this.ParsePairKey);
            default:
                return this.ParseNodeThen(NodePlace.Flow, this.ParseFlowSequenceEntry);
        }
    }

    private YamlEvent ParsePairKey()
    {
        YamlToken token = this.Current;
        if (token.Kind is not (YamlTokenKind.Value or YamlTokenKind.FlowEntry or YamlTokenKind.FlowSequenceEnd))
        {
            return this.ParseNodeThen(NodePlace.Flow, this.ParsePairValue);
        }

        // The library steps over the token here, although it does not belong to the key, and so rejects "[? : a]".
        this.scanner.Take();
        return this.EmptyScalarThen(token.Start, this.ParsePairValue);
    }

    private YamlEvent ParsePairValue()
    {
        YamlToken token = this.Current;
        return token.Kind == YamlTokenKind.Value && this.TakeAndPeek().Kind is not (YamlTokenKind.FlowEntry or YamlTokenKind.FlowSequenceEnd)
            ? this.ParseNodeThen(NodePlace.Flow, this.ParsePairEnd)
            : this.EmptyScalarThen(token.Start, this.ParsePairEnd);
    }

    private YamlEvent ParsePairEnd()
    {
        this.step = this.ParseFlowSequenceEntry;
        return new YamlEvent(YamlEventKind.CollectionEnd, this.Current.Start.Line + 1);
    }

    private YamlEvent ParseFirstFlowMappingKey()
    {
        this.EnterCollection();
        return this.ParseFlowMappingKeyAfterComma();
    }

    private YamlEvent ParseFlowMappingKey()
    {
        this.TakeComma(YamlTokenKind.FlowMappingEnd, "did not find expected ',' or '}'");
        return this.ParseFlowMappingKeyAfterComma();
    }

    private YamlEvent ParseFlowMappingKeyAfterComma()
    {
        switch (this.Current.Kind)
        {
            case YamlTokenKind.FlowMappingEnd:
                return this.LeaveCollection();
            case YamlTokenKind.Key:
                return this.ParseMarkedFlowMappingKey();
            default:
                return this.ParseNodeThen(NodePlace.Flow, this.ParseLeftOutFlowMappingValue);
        }
    }

    private YamlEvent ParseMarkedFlowMappingKey()
    {
        YamlToken token = this.TakeAndPeek();
        return token.Kind is YamlTokenKind.Value or YamlTokenKind.FlowEntry or YamlTokenKind.FlowMappingEnd
            ? this.EmptyScalarThen(token.Start, this.ParseFlowMappingValue)
            : this.ParseNodeThen(NodePlace.Flow, this.ParseFlowMappingValue);
    }

    private YamlEvent ParseFlowMappingValue()
    {
        YamlToken token = this.Current;
        if (token.Kind == YamlTokenKind.Value)
        {
            token = this.TakeAndPeek();
            if (token.Kind is not (YamlTokenKind.FlowEntry or YamlTokenKind.FlowMappingEnd))
            {
                return this.ParseNodeThen(NodePlace.Flow, this.ParseFlowMappingKey);
            }
        }

        return this.EmptyScalarThen(token.Start, this.ParseFlowMappingKey);
    }

    private YamlEvent ParseLeftOutFlowMappingValue() => this.EmptyScalarThen(this.Current.Start, this.ParseFlowMappingKey);

    /// <summary>Where a node is, which decides the collections it may be.</summary>
    private enum NodePlace
    {
        /// <summary>Inside brackets or braces: only collections in brackets or braces.</summary>
        Flow,

        /// <summary>In a document or a block sequence.</summary>
        Block,

        /// <summary>In a block mapping, where a sequence need not be indented further.</summary>
        BlockMapping,
    }
}
