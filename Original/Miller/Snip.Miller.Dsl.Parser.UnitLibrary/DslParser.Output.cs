namespace Snip.Miller.Dsl.Parser;

/// <summary>The output statements of the parser: print, dump, tee and emit, with their redirects.</summary>
public sealed partial class DslParser
{
    private static readonly Dictionary<string, string> RedirectNodeTypes = new(StringComparer.Ordinal)
    {
        ["op_gt"] = "RedirectWrite",
        ["op_shift_right"] = "RedirectAppend",
        ["op_bit_or"] = "RedirectPipe",
    };

    private bool AtRedirect()
    {
        return RedirectNodeTypes.ContainsKey(tokens.Current.Type);
    }

    /// <summary>Parses <c>&gt;</c>, <c>&gt;&gt;</c> or <c>|</c> and the target after it: stdout, stderr or an Rvalue.</summary>
    private DslNode ParseRedirector()
    {
        if (!AtRedirect())
        {
            throw Unexpected();
        }

        DslToken redirect = tokens.Advance();
        DslNode target = tokens.Current.Type switch
        {
            "kw_stdout" => NodeOf("RedirectTargetStdout", tokens.Advance()),
            "kw_stderr" => NodeOf("RedirectTargetStderr", tokens.Advance()),
            _ => WrapRedirectTarget(ParseRvalue()),
        };
        return NodeOf(RedirectNodeTypes[redirect.Type], redirect, target);
    }

    private static DslNode WrapRedirectTarget(DslNode rvalue)
    {
        return NodeTokenOf("RedirectTargetRvalue", rvalue, rvalue);
    }

    /// <summary>Parses print, printn or dump: bare, with arguments, with a redirect, or with a redirect and arguments.</summary>
    private DslNode ParseRedirectableOutput(string nodeType)
    {
        if (tokens.Peek(1).Type is not ("op_gt" or "op_shift_right" or "op_bit_or"))
        {
            return ParseKeywordWithArguments(nodeType, required: false);
        }

        DslToken keyword = tokens.Advance();
        DslNode redirect = ParseRedirector();
        return tokens.Accept("comma")
            ? NodeOf(nodeType, keyword, redirect, ParseFunctionArguments(null))
            : NodeOf(nodeType, keyword, redirect);
    }

    private DslNode ParseTeeStatement()
    {
        DslToken keyword = tokens.Advance();
        DslNode redirect = ParseRedirector();
        tokens.Expect("comma");
        return NodeOf("TeeStatement", keyword, redirect, NodeOf("FullSrec", tokens.Expect("full_srec")));
    }

    /// <summary>
    /// Parses emit, emitp or emitf: arguments, a parenthesized lashed list of two or more, a lashed
    /// list and then arguments, each optionally after a redirect.
    /// </summary>
    private DslNode ParseEmitStatement(string nodeType)
    {
        DslToken keyword = tokens.Advance();
        DslNode? redirect = null;
        if (AtRedirect())
        {
            redirect = ParseRedirector();
            tokens.Expect("comma");
        }

        (DslNode? lashed, DslNode arguments) = ParseEmittables();
        List<DslNode> children = redirect is null ? [] : [redirect];
        if (lashed is not null)
        {
            children.Add(lashed);
        }

        children.Add(arguments);
        bool adoptsArguments = redirect is null && children.Count == 1;
        return NodeOf(nodeType, keyword, adoptsArguments ? [.. arguments.Children] : children);
    }

    /// <summary>
    /// Parses what follows emit: when it opens with a parenthesis holding a comma, that is the
    /// lashed list (returned first, with any arguments after it second, or alone as the arguments).
    /// </summary>
    private (DslNode? Lashed, DslNode Arguments) ParseEmittables()
    {
        if (!tokens.Accept("lparen"))
        {
            return (null, ParseFunctionArguments(null));
        }

        DslNode first = ParseRvalue();
        if (!tokens.Accept("comma"))
        {
            tokens.Expect("rparen");
            return (null, ParseFunctionArguments(ParseTernary(NodeTokenOf("Parenthesized", first, first))));
        }

        DslNode rest = ParseFunctionArguments(null);
        tokens.Expect("rparen");
        DslNode lashed = LiteralNode("args", "FcnArgs", [first, .. rest.Children]);
        return tokens.Accept("comma") ? (lashed, ParseFunctionArguments(null)) : (null, lashed);
    }
}
