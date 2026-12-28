using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>The expressions: literals, variables, collections and indexing (Go's <c>BuildEvaluableNode</c>).</summary>
internal sealed partial class DslCompiler
{
    private static readonly Dictionary<string, Func<DslState, MillerValue>> ContextVariables = new(StringComparer.Ordinal)
    {
        ["ctx_NR"] = state => MillerValue.FromInt(state.Context.RecordNumber),
        ["ctx_FNR"] = state => MillerValue.FromInt(state.Context.FileRecordNumber),
        ["ctx_FILENAME"] = state => MillerValue.FromString(state.Context.FileName),
        ["ContextVariable"] = state => MillerValue.FromInt(state.Context.FileNumber),
        ["ctx_NF"] = state => state.Record is null ? MillerValue.Absent : MillerValue.FromInt(state.Record.Count),
        ["ctx_IPS"] = state => MillerValue.FromString(state.Environment.Separators.InputPairSeparator),
        ["ctx_IFS"] = state => MillerValue.FromString(state.Environment.Separators.InputFieldSeparator),
        ["ctx_IRS"] = state => MillerValue.FromString(state.Environment.Separators.InputRecordSeparator),
        ["ctx_OPS"] = state => MillerValue.FromString(state.Environment.Separators.OutputPairSeparator),
        ["ctx_OFS"] = state => MillerValue.FromString(state.Environment.Separators.OutputFieldSeparator),
        ["ctx_ORS"] = state => MillerValue.FromString(state.Environment.Separators.OutputRecordSeparator),
        ["ctx_FLATSEP"] = state => MillerValue.FromString(state.Environment.Separators.FlattenSeparator),
    };

    private static readonly string[] SliceNodeTypes = ["ArraySliceLoHi", "ArraySliceLoOnly", "ArraySliceHiOnly", "ArraySliceFull"];

    private static readonly HashSet<string> SliceTypesWithLower = new(StringComparer.Ordinal) { "ArraySliceLoHi", "ArraySliceLoOnly" };

    private static readonly HashSet<string> SliceTypesWithUpper = new(StringComparer.Ordinal) { "ArraySliceLoHi", "ArraySliceHiOnly" };

    /// <summary>Gives the name a <c>$name</c>, <c>${name}</c>, <c>@name</c> or <c>@{name}</c> token stands for.</summary>
    /// <param name="tokenText">The token as written.</param>
    /// <returns>The name.</returns>
    internal static string StripSigil(string tokenText) =>
        tokenText.Length >= 3 && tokenText[1] == '{' && tokenText[^1] == '}' ? tokenText[2..^1] : tokenText[1..];

    // The compilers that need no compiler instance; kept apart so that the building method stays simple.
    private static readonly Dictionary<string, Func<DslNode, DslEvaluable>> LeafCompilers = new(StringComparer.Ordinal)
    {
        ["int_literal"] = node => DslLiterals.CompileInt(node.TokenText),
        ["float_literal"] = node => DslLiterals.CompileFloat(node.TokenText),
        ["bool_literal"] = node => DslLiterals.CompileBoolean(node.TokenText),
        ["bytes_literal"] = node => DslLiterals.CompileBytes(node.TokenText),
        ["null_literal"] = _ => DslLiterals.Constant(MillerValue.Null),
        ["string_literal"] = node => DslStringLiterals.Compile(node.TokenText),
        ["RegexCaseInsensitive"] = node => DslLiterals.Constant(MillerValue.FromString(node.TokenText + "i")),
        ["Constant"] = node => DslLiterals.Constant(MillerValue.FromFloat(node.TokenText == "M_PI" ? Math.PI : Math.E)),
        ["FullSrec"] = _ => state => state.Record is null ? state.AbsentRead("$*") : MillerValue.FromMap(state.Record),
        ["FullOosvar"] = _ => state => MillerValue.FromMap(state.Oosvars),
        ["Panic"] = _ => EvaluatePanicToken,
    };

    // mlr's %%%panic%%% token, there to show that an operand was short-circuited: evaluating it is a Go panic, whose
    // first line snip writes without the goroutine trace (ADR-0124).
    private static MillerValue EvaluatePanicToken(DslState state) =>
        throw new MillerDslException("panic: Internal coding error detected at file leaves.go line 740: Panic token was evaluated, not short-circuited.\n") { ExitCode = 2 };

    private Dictionary<string, Func<DslNode, DslEvaluable>> BuildExpressionCompilers()
    {
        Dictionary<string, Func<DslNode, DslEvaluable>> compilers = new(LeafCompilers, StringComparer.Ordinal)
        {
            ["DirectFieldValue"] = this.CompileFieldValue,
            ["BracedFieldValue"] = this.CompileFieldValue,
            ["IndirectFieldValue"] = this.CompileIndirectFieldValue,
            ["DirectOosvarValue"] = this.CompileOosvarValue,
            ["BracedOosvarValue"] = this.CompileOosvarValue,
            ["IndirectOosvarValue"] = this.CompileIndirectOosvarValue,
            ["EnvironmentVariable"] = this.CompileEnvironmentVariable,
            ["ArrayLiteral"] = this.CompileArrayLiteral,
            ["MapLiteral"] = this.CompileMapLiteral,
            ["ArrayOrMapIndexAccess"] = this.CompileIndexAccess,
            ["Parenthesized"] = node => this.CompileExpression(node.Children[0]),
            ["Operator"] = this.CompileCall,
            ["FunctionCallsite"] = this.CompileCall,
            ["DotOperator"] = this.CompileCall,
            ["LocalVariable"] = this.CompileLocalVariable,
            ["UnnamedFunctionDefinition"] = this.CompileFunctionLiteral,
        };
        foreach (string contextNodeType in ContextVariables.Keys)
        {
            Func<DslState, MillerValue> read = ContextVariables[contextNodeType];
            compilers[contextNodeType] = _ => state => read(state);
        }

        foreach (string sliceNodeType in SliceNodeTypes)
        {
            compilers[sliceNodeType] = this.CompileSlice;
        }

        return compilers;
    }

    // Go's LocalVariableNode: the local, else the named function of that name as a funct value, else absent.
    private DslEvaluable CompileLocalVariable(DslNode node)
    {
        string name = node.TokenText;
        return state => state.Locals.Get(name)
            ?? (this.Program.Functions.TryGetValue(name, out DslUserFunction? function) ? function.ToValue() : state.AbsentRead("local variable " + name));
    }

    private DslEvaluable CompileFieldValue(DslNode node)
    {
        string name = StripSigil(node.TokenText);
        return state => state.Record is null ? state.AbsentRead("$*") : FoundOrAbsentRead(state, state.Record.Get(name), "$" + name);
    }

    private DslEvaluable CompileOosvarValue(DslNode node)
    {
        string name = StripSigil(node.TokenText);
        return state => FoundOrAbsentRead(state, state.Oosvars.Get(name), "@" + name);
    }

    /// <summary>Gives a value a read found, or, when it found nothing, absent (or the strict-mode stop) naming the read.</summary>
    /// <param name="state">The program's state.</param>
    /// <param name="found">What the read found: absent when nothing.</param>
    /// <param name="description">The read, as mlr names it.</param>
    /// <returns>The value.</returns>
    private static MillerValue FoundOrAbsentRead(DslState state, MillerValue found, string description) =>
        found.Kind == MillerValueKind.Absent ? state.AbsentRead(description) : found;

    private DslEvaluable CompileIndirectFieldValue(DslNode node)
    {
        DslNode child = node.Children[0];
        if (IsSingletonArrayLiteral(child))
        {
            DslNode inner = child.Children[0];
            bool byValue = IsSingletonArrayLiteral(inner);
            DslEvaluable position = this.CompileExpression(byValue ? inner.Children[0] : inner);
            return state => PositionalField(state, position(state), byValue);
        }

        DslEvaluable name = this.CompileExpression(child);
        return state => IndirectField(state, name(state));
    }

    private static bool IsSingletonArrayLiteral(DslNode node) => node.NodeType == "ArrayLiteral" && node.Children.Count == 1;

    private static MillerValue PositionalField(DslState state, MillerValue position, bool byValue)
    {
        (string open, string close) = byValue ? ("$[[[", "]]]") : ("$[[", "]]");
        if (position.Kind != MillerValueKind.Int)
        {
            return position.Kind == MillerValueKind.Absent ? state.AbsentRead(open + "(absent)" + close) : DslCollectionAccess.NotAnIntPosition(position);
        }

        // mlr 6.24.0 panics here when there is no record (in a subroutine an end block calls); snip gives absent.
        MillerValue record = state.Record is null ? MillerValue.FromMap(new MillerMap()) : MillerValue.FromMap(state.Record);
        MillerValue found = byValue ? DslCollectionAccess.PositionalValue(record, position.IntValue) : DslCollectionAccess.PositionalName(record, position.IntValue);
        return FoundOrAbsentRead(state, found, open + state.Text.Of(position) + close);
    }

    private static MillerValue IndirectField(DslState state, MillerValue name)
    {
        if (name.Kind == MillerValueKind.Absent)
        {
            return state.AbsentRead("$[(absent)]");
        }

        if (state.Record is null)
        {
            return state.AbsentRead("$*");
        }

        try
        {
            return FoundOrAbsentRead(state, DslCollectionAccess.GetWithIndex(state.Record, name), "$[" + state.Text.Of(name) + "]");
        }
        catch (DslRuntimeException exception)
        {
            throw exception.ToStop();
        }
    }

    private DslEvaluable CompileIndirectOosvarValue(DslNode node)
    {
        DslEvaluable name = this.CompileExpression(node.Children[0]);
        return state =>
        {
            MillerValue nameValue = name(state);
            if (nameValue.Kind == MillerValueKind.Absent)
            {
                return state.AbsentRead("@[(absent)]");
            }

            string text = state.Text.Of(nameValue);
            return FoundOrAbsentRead(state, state.Oosvars.Get(text), "@[" + text + "]");
        };
    }

    private DslEvaluable CompileEnvironmentName(DslNode child) =>
        child.NodeType == "non_sigil_name" ? DslLiterals.Constant(MillerValue.FromString(child.TokenText)) : this.CompileExpression(child);

    private DslEvaluable CompileEnvironmentVariable(DslNode node)
    {
        // mlr reads ENV[HOME] as ENV["HOME"], even where a local or a function is named HOME; an assignment uses the local's value.
        DslNode child = node.Children[0];
        DslEvaluable name = child.NodeType == "LocalVariable"
            ? DslLiterals.Constant(MillerValue.FromString(child.TokenText))
            : this.CompileEnvironmentName(child);
        return state =>
        {
            MillerValue nameValue = name(state);
            return nameValue.Kind switch
            {
                MillerValueKind.Absent => state.AbsentRead("ENV[(absent)]"),
                MillerValueKind.String => MillerValue.FromString(state.Environment.EnvironmentVariables.Get(nameValue.OutputText) ?? string.Empty),
                _ => MillerError.UnacceptableTypes("ENV[]", nameValue),
            };
        };
    }

    private DslEvaluable CompileArrayLiteral(DslNode node)
    {
        DslEvaluable[] elements = [.. node.Children.Select(this.CompileExpression)];
        return state => MillerValue.FromArray([.. elements.Select(element => element(state))]);
    }

    private DslEvaluable CompileMapLiteral(DslNode node)
    {
        // A map literal inside this one is new and holds copies already: copying it at every level would take time with the square of the depth.
        (DslEvaluable Key, DslEvaluable Value, bool IsMapLiteral)[] pairs =
            [.. node.Children.Select(pair => (this.CompileExpression(pair.Children[0]), this.CompileExpression(pair.Children[1]), pair.Children[1].NodeType == "MapLiteral"))];
        return state =>
        {
            MillerMap map = new();
            foreach ((DslEvaluable key, DslEvaluable value, bool isMapLiteral) in pairs)
            {
                MillerValue keyValue = key(state);
                MillerValue entryValue = value(state);
                PutLiteralEntry(map, keyValue, isMapLiteral ? entryValue : entryValue.DeepCopy());
            }

            return MillerValue.FromMap(map);
        };
    }

    private static void PutLiteralEntry(MillerMap map, MillerValue key, MillerValue value)
    {
        if (value.Kind != MillerValueKind.Absent && key.Kind is MillerValueKind.String or MillerValueKind.Empty or MillerValueKind.Int)
        {
            map.Put(key.OutputText, value);
        }
    }

    private DslEvaluable CompileIndexAccess(DslNode node)
    {
        DslEvaluable baseValue = this.CompileExpression(node.Children[0]);
        DslEvaluable index = this.CompileExpression(node.Children[1]);
        return state => DslCollectionAccess.Index(baseValue(state), index(state));
    }

    private DslEvaluable CompileSlice(DslNode node)
    {
        DslEvaluable baseValue = this.CompileExpression(node.Children[0]);
        DslEvaluable lower = SliceTypesWithLower.Contains(node.NodeType) ? this.CompileExpression(node.Children[1]) : EmptyBound;
        DslEvaluable upper = SliceTypesWithUpper.Contains(node.NodeType) ? this.CompileExpression(node.Children[^1]) : EmptyBound;
        MillerFunction substring = this.environment.Functions.Resolve("substr1", 3).Implementation!;
        MillerFunctionContext context = this.environment.FunctionContext;
        return state => Slice(baseValue(state), lower(state), upper(state), call => substring(new MillerFunctionCall("substr1", call, context)));
    }

    private static readonly DslEvaluable EmptyBound = _ => MillerValue.Empty;

    private static MillerValue Slice(MillerValue value, MillerValue lower, MillerValue upper, Func<MillerValue[], MillerValue> substring) => value.Kind switch
    {
        MillerValueKind.Absent => MillerValue.Absent,
        MillerValueKind.String => substring([value, lower, upper]),
        MillerValueKind.Array => DslCollectionAccess.SliceArray(value.ArrayValue, lower, upper),
        _ => MillerError.Because($"cannot slice base value {value} with non-array type {value.TypeName}"),
    };
}
