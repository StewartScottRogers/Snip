using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Parser;

/// <summary>
/// The semantic action of each rule of jq-1.8.2's <c>src/parser.y</c>, indexed by bison's rule number: each builds the
/// rule's syntax node, or reports the error jq's action reports.
/// </summary>
internal static class JqGrammarActions
{
    private const string UnusualField = "try .[\"field\"] instead of .field for unusually named fields";
    private const string ParenthesizeKey = "May need parentheses around object key expression";

    private static readonly Dictionary<string, JqConstantKind> NamedConstants = new(StringComparer.Ordinal)
    {
        ["true"] = JqConstantKind.True,
        ["false"] = JqConstantKind.False,
        ["null"] = JqConstantKind.Null,
    };

    private static readonly Func<JqReduction, object?>[] Actions =
    [
        null!, // 0: bison's reserved rule.
        null!, // 1: $accept: TopLevel "end of file", which accepts rather than reduces.
        r => new JqProgram(r.Optional<JqNode>(1), r.Value<List<JqImport>>(2), [], r.Node(3)),
        r => new JqProgram(r.Optional<JqNode>(1), r.Value<List<JqImport>>(2), r.Value<List<JqFunctionDefinition>>(3), null),
        r => null,
        r => ModuleMetadata(r, 2),
        r => new List<JqImport>(),
        r => Prepend(r.Optional<JqImport>(1), r.Value<List<JqImport>>(2)),
        r => new List<JqFunctionDefinition>(),
        r => Prepend(r.Value<JqFunctionDefinition>(1), r.Value<List<JqFunctionDefinition>>(2)),
        r => r.At(new JqFunctionScope(r.Value<JqFunctionDefinition>(1), r.Node(2))),
        r => r.At(new JqBind(r.Node(1), r.Value<List<JqPattern>>(3), r.Node(5))),
        r => r.At(new JqLabel(r.Text(2), r.Node(4))),
        r => r.At(new JqPipe(r.Node(1), r.Node(3))),
        r => r.At(new JqComma(r.Node(1), r.Node(3))),
        r => r.Node(1),
        r => Binary(r, JqBinaryOperator.Alternative),
        r => Assignment(r, JqAssignmentOperator.Assign),
        r => Binary(r, JqBinaryOperator.Or),
        r => Binary(r, JqBinaryOperator.And),
        r => Assignment(r, JqAssignmentOperator.Alternative),
        r => Assignment(r, JqAssignmentOperator.Update),
        r => Binary(r, JqBinaryOperator.Add),
        r => Assignment(r, JqAssignmentOperator.Add),
        r => Binary(r, JqBinaryOperator.Subtract),
        r => Assignment(r, JqAssignmentOperator.Subtract),
        r => Binary(r, JqBinaryOperator.Multiply),
        r => Assignment(r, JqAssignmentOperator.Multiply),
        r => Binary(r, JqBinaryOperator.Divide),
        r => Binary(r, JqBinaryOperator.Modulo),
        r => Assignment(r, JqAssignmentOperator.Divide),
        r => Assignment(r, JqAssignmentOperator.Modulo),
        r => Binary(r, JqBinaryOperator.Equal),
        r => Binary(r, JqBinaryOperator.NotEqual),
        r => Binary(r, JqBinaryOperator.Less),
        r => Binary(r, JqBinaryOperator.Greater),
        r => Binary(r, JqBinaryOperator.LessOrEqual),
        r => Binary(r, JqBinaryOperator.GreaterOrEqual),
        r => r.Node(1),
        r => r.Value<JqImport>(1),
        r => ImportMetadata(r),
        r => new JqImport(r.Text(2), r.Text(4), true, null),
        r => new JqImport(r.Text(2), r.Text(4), false, null),
        r => new JqImport(r.Text(2), null, false, null),
        r => ImportPath(r),
        r => r.At(new JqFunctionDefinition(r.Text(2), [], r.Node(4))),
        r => r.At(new JqFunctionDefinition(r.Text(2), r.Value<List<JqParameter>>(4), r.Node(7))),
        r => new List<JqParameter> { r.Value<JqParameter>(1) },
        r => Append(r.Value<List<JqParameter>>(1), r.Value<JqParameter>(3)),
        r => new JqParameter(r.Text(1), true),
        r => new JqParameter(r.Text(1), false),
        r => r.Text(1),
        r => "text",
        r => r.At(new JqString(r.Text(1), r.Value<List<JqNode>>(2))),
        r => new List<JqNode>(),
        r => Append(r.Value<List<JqNode>>(1), r.At(new JqStringText(r.Text(2)))),
        r => Append(r.Value<List<JqNode>>(1), r.Node(3)),
        r => r.At(new JqIf(r.Node(2), r.Node(4), r.Optional<JqNode>(5))),
        r => r.Node(2),
        r => null,
        r => r.At(new JqIdentity()),
        r => r.At(new JqRecurseAll()),
        r => r.At(new JqBreak(r.Text(2))),
        r => Failed(r, "break requires a label to break to"),
        r => r.At(new JqIndex(r.Node(1), FieldKey(r, 2), true)),
        r => r.At(new JqIndex(new JqIdentity(), FieldKey(r, 1), true)),
        r => r.At(new JqIndex(r.Node(1), r.Node(3), true)),
        r => r.At(new JqIndex(new JqIdentity(), r.Node(2), true)),
        r => r.At(new JqIndex(r.Node(1), FieldKey(r, 2), false)),
        r => r.At(new JqIndex(new JqIdentity(), FieldKey(r, 1), false)),
        r => r.At(new JqIndex(r.Node(1), r.Node(3), false)),
        r => r.At(new JqIndex(new JqIdentity(), r.Node(2), false)),
        r => Failed(r, UnusualField),
        r => Failed(r, UnusualField),
        r => r.At(new JqIndex(r.Node(1), r.Node(3), true)),
        r => r.At(new JqIndex(r.Node(1), r.Node(3), false)),
        r => r.At(new JqIndex(r.Node(1), r.Node(4), true)),
        r => r.At(new JqIndex(r.Node(1), r.Node(4), false)),
        r => r.At(new JqIterate(r.Node(1), true)),
        r => r.At(new JqIterate(r.Node(1), false)),
        r => r.At(new JqIterate(r.Node(1), true)),
        r => r.At(new JqIterate(r.Node(1), false)),
        r => r.At(new JqSlice(r.Node(1), r.Node(3), r.Node(5), true)),
        r => r.At(new JqSlice(r.Node(1), r.Node(3), null, true)),
        r => r.At(new JqSlice(r.Node(1), null, r.Node(4), true)),
        r => r.At(new JqSlice(r.Node(1), r.Node(3), r.Node(5), false)),
        r => r.At(new JqSlice(r.Node(1), r.Node(3), null, false)),
        r => r.At(new JqSlice(r.Node(1), null, r.Node(4), false)),
        r => r.At(new JqTry(r.Node(1), null)),
        r => r.At(new JqConstant(JqConstantKind.Number, r.Text(1))),
        r => r.Node(1),
        r => r.At(new JqFormat(r.Text(1))),
        r => r.At(new JqNegate(r.Node(2))),
        r => r.Node(2),
        r => r.At(new JqArray(r.Node(2))),
        r => r.At(new JqArray(null)),
        r => r.At(new JqObject(r.Value<List<JqObjectEntry>>(2))),
        r => r.At(new JqReduce(r.Node(2), r.Value<List<JqPattern>>(4), r.Node(6), r.Node(8))),
        r => r.At(new JqForeach(r.Node(2), r.Value<List<JqPattern>>(4), r.Node(6), r.Node(8), r.Node(10))),
        r => r.At(new JqForeach(r.Node(2), r.Value<List<JqPattern>>(4), r.Node(6), r.Node(8), null)),
        r => r.At(new JqIf(r.Node(2), r.Node(4), r.Optional<JqNode>(5))),
        r => FailedWith(r, "Possibly unterminated 'if' statement", 2),
        r => r.At(new JqTry(r.Node(2), r.Node(4))),
        r => FailedWith(r, "Possibly unterminated 'try' statement", 2),
        r => r.At(new JqTry(r.Node(2), null)),
        r => r.At(new JqVariable(r.Text(4), true)),
        r => r.At(new JqVariable(r.Text(1), false)),
        r => r.At(new JqLocation(r.Line())),
        r => Identifier(r),
        r => new JqCall(r.Text(1), r.Value<List<JqNode>>(3)).Spanning(r.SpanOf(1).Start, r.SpanOf(1).End),
        r => r.At(new JqIdentity()),
        r => r.At(new JqIdentity()),
        r => r.Node(1),
        r => r.At(new JqIdentity()),
        r => new List<JqNode> { r.Node(1) },
        r => Append(r.Value<List<JqNode>>(1), r.Node(3)),
        r => r.Node(1),
        r => Append(r.Value<List<JqPattern>>(1), r.Value<JqPattern>(3)),
        r => new List<JqPattern> { r.Value<JqPattern>(1) },
        r => Append(r.Value<List<JqPattern>>(1), r.Value<JqPattern>(3)),
        r => new List<JqPattern> { r.Value<JqPattern>(1) },
        r => new JqVariablePattern(r.Text(1)),
        r => new JqArrayPattern(r.Value<List<JqPattern>>(2)),
        r => new JqObjectPattern(r.Value<List<JqObjectPatternEntry>>(2)),
        r => new List<JqPattern> { r.Value<JqPattern>(1) },
        r => Append(r.Value<List<JqPattern>>(1), r.Value<JqPattern>(3)),
        r => new List<JqObjectPatternEntry> { r.Value<JqObjectPatternEntry>(1) },
        r => Append(r.Value<List<JqObjectPatternEntry>>(1), r.Value<JqObjectPatternEntry>(3)),
        r => new JqObjectPatternEntry(JqString.Of(r.Text(1)), r.Text(1), null),
        r => new JqObjectPatternEntry(JqString.Of(r.Text(1)), r.Text(1), r.Value<JqPattern>(3)),
        r => new JqObjectPatternEntry(JqString.Of(r.Text(1)), null, r.Value<JqPattern>(3)),
        r => new JqObjectPatternEntry(JqString.Of(r.Text(1)), null, r.Value<JqPattern>(3)),
        r => new JqObjectPatternEntry(r.Node(1), null, r.Value<JqPattern>(3)),
        r => new JqObjectPatternEntry(ObjectKey(r, 2), null, r.Value<JqPattern>(5)),
        r => FailedPatternKey(r),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => r.Text(1),
        r => new List<JqObjectEntry>(),
        r => new List<JqObjectEntry> { r.Value<JqObjectEntry>(1) },
        r => Prepend(r.Value<JqObjectEntry>(1), r.Value<List<JqObjectEntry>>(3)),
        r => new JqObjectEntry(JqString.Of(r.Text(1)), r.Node(3)),
        r => new JqObjectEntry(JqString.Of(r.Text(1)), r.Node(3)),
        r => new JqObjectEntry(r.Node(1), r.Node(3)),
        r => new JqObjectEntry(r.Node(1), null),
        r => new JqObjectEntry(r.At(new JqVariable(r.Text(1), false)), r.Node(3)),
        r => new JqObjectEntry(JqString.Of(r.Text(1)), r.At(new JqVariable(r.Text(1), false))),
        r => FieldEntry(r),
        r => new JqObjectEntry(JqString.Of("__loc__"), r.At(new JqLocation(r.Line()))),
        r => FieldEntry(r),
        r => new JqObjectEntry(ObjectKey(r, 2), r.Node(5)),
        r => FailedEntryKey(r),
        r => r.At(new JqPipe(r.Node(1), r.Node(3))),
        r => r.Node(1),
    ];

    /// <summary>Gets the number of rules the actions cover, bison's reserved rule 0 included.</summary>
    internal static int RuleCount => Actions.Length;

    /// <summary>
    /// Runs the semantic action of a rule.
    /// </summary>
    /// <param name="rule">bison's rule number.</param>
    /// <param name="reduction">The rule's right-hand side.</param>
    /// <returns>The rule's semantic value.</returns>
    internal static object? Reduce(int rule, JqReduction reduction) => Actions[rule](reduction);

    private static JqNode Binary(JqReduction r, JqBinaryOperator op) => r.At(new JqBinary(op, r.Node(1), r.Node(3)));

    private static JqNode Assignment(JqReduction r, JqAssignmentOperator op) => r.At(new JqAssignment(op, r.Node(1), r.Node(3)));

    private static List<T> Prepend<T>(T? item, List<T> list)
        where T : class
    {
        if (item is not null)
        {
            list.Insert(0, item);
        }

        return list;
    }

    private static List<T> Append<T>(List<T> list, T item)
    {
        list.Add(item);
        return list;
    }

    private static JqString FieldKey(JqReduction r, int position)
    {
        (int start, int end) = r.SpanOf(position);
        return (JqString)JqString.Of(r.Text(position)).Spanning(start, end);
    }

    private static JqNode Failed(JqReduction r, string message)
    {
        r.Fail(message);
        return r.At(new JqIdentity());
    }

    private static JqNode FailedWith(JqReduction r, string message, int position)
    {
        r.Fail(message);
        return r.Node(position);
    }

    private static JqObjectPatternEntry FailedPatternKey(JqReduction r)
    {
        r.Fail(ParenthesizeKey);
        return new JqObjectPatternEntry(new JqIdentity(), null, r.Value<JqPattern>(3));
    }

    private static JqObjectEntry FailedEntryKey(JqReduction r)
    {
        r.Fail(1, ParenthesizeKey);
        return new JqObjectEntry(new JqIdentity(), r.Node(3));
    }

    private static JqObjectEntry FieldEntry(JqReduction r) =>
        new(JqString.Of(r.Text(1)), r.At(new JqIndex(new JqIdentity(), JqString.Of(r.Text(1)), false)));

    private static JqNode Identifier(JqReduction r)
    {
        string name = r.Text(1);
        return r.At(NamedConstants.TryGetValue(name, out JqConstantKind kind) ? new JqConstant(kind, name) : new JqCall(name, []));
    }

    private static JqNode ObjectKey(JqReduction r, int position)
    {
        JqNode key = r.Node(position);
        if (key is JqConstant constant)
        {
            r.Fail(position, $"Cannot use {constant.ConstantKind} ({constant.Text}) as object key");
        }

        return key;
    }

    private static JqNode? ModuleMetadata(JqReduction r, int position)
    {
        JqNode metadata = r.Node(position);
        string? kind = metadata.ConstantKind;
        if (kind is null)
        {
            r.Fail(position, "Module metadata must be constant");
            return null;
        }

        if (kind != "object")
        {
            r.Fail(position, "Module metadata must be an object");
            return null;
        }

        return metadata;
    }

    private static JqImport? ImportMetadata(JqReduction r)
    {
        JqNode? metadata = ModuleMetadata(r, 2);
        return metadata is null ? null : r.Value<JqImport>(1) with { Metadata = metadata };
    }

    private static string ImportPath(JqReduction r)
    {
        JqString path = r.Value<JqString>(1);
        if (!path.IsConstant)
        {
            r.Fail(1, "Import path must be constant");
            return string.Empty;
        }

        return path.ConstantText;
    }
}
