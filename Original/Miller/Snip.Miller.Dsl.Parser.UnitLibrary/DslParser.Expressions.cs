namespace Snip.Miller.Dsl.Parser;

/// <summary>The expression (Rvalue) half of the parser: Miller's precedence chain, loosest first.</summary>
public sealed partial class DslParser
{
    private static readonly string[][] BinaryLevels =
    [
        ["op_logical_or"],
        ["op_logical_xor"],
        ["op_logical_and"],
        ["op_eqtilde", "op_negtilde", "op_eqeq", "op_ne", "op_spaceship"],
        ["op_gt", "op_ge", "op_lt", "op_le"],
        ["op_bit_or"],
        ["op_bit_xor"],
        ["op_bit_and"],
        ["op_shift_left", "op_shift_right", "op_shift_right_unsigned"],
        ["op_plus", "op_minus", "op_dot_plus", "op_dot_minus"],
        ["op_star", "op_slash", "op_slash_slash", "op_percent", "op_dot_star", "op_dot_slash", "op_dot_slash_slash"],
        ["op_dot"],
    ];

    /// <summary>The index in <see cref="BinaryLevels"/> of each operator's level.</summary>
    private static readonly Dictionary<string, int> LevelOfBinaryOperator = BinaryLevels
        .SelectMany((operators, level) => operators.Select(type => (Type: type, Level: level)))
        .ToDictionary(entry => entry.Type, entry => entry.Level, StringComparer.Ordinal);

    private static readonly HashSet<string> PrefixOperators =
        ["op_plus", "op_minus", "op_dot_plus", "op_dot_minus", "op_bang", "op_tilde"];

    private DslNode ParseRvalue()
    {
        return ParseTernary(null);
    }

    /// <summary>Parses an Rvalue whose first operand, <paramref name="seed"/>, is already parsed (when not null).</summary>
    private DslNode ParseTernary(DslNode? seed)
    {
        return DslCallStack.Run((Parser: this, Seed: seed), static step => step.Parser.ParseTernaryOnThisStack(step.Seed));
    }

    private DslNode ParseTernaryOnThisStack(DslNode? seed)
    {
        DslNode condition = ParseBinary(0, seed);
        if (!tokens.At("op_ternary"))
        {
            return condition;
        }

        DslToken question = tokens.Advance();
        DslNode whenTrue = ParseTernary(null);
        tokens.Expect("colon");
        DslNode whenFalse = ParseTernary(null);
        return NodeOf("Operator", question, condition, whenTrue, whenFalse);
    }

    /// <summary>
    /// Parses the left-associative operators from <paramref name="loosestLevel"/> of <see cref="BinaryLevels"/> up, by
    /// precedence climbing: a nested expression takes one frame of the call stack here, not one for each level.
    /// </summary>
    private DslNode ParseBinary(int loosestLevel, DslNode? seed)
    {
        DslNode left = ParseUnary(seed);
        while (LevelOfBinaryOperator.TryGetValue(tokens.Current.Type, out int level) && level >= loosestLevel)
        {
            DslToken op = tokens.Advance();
            DslNode right = ParseBinary(level + 1, null);
            left = NodeOf(op.Type == "op_dot" ? "DotOperator" : "Operator", op, left, right);
        }

        return left;
    }

    private DslNode ParseUnary(DslNode? seed)
    {
        if (seed is null && PrefixOperators.Contains(tokens.Current.Type))
        {
            DslToken op = tokens.Advance();
            return NodeOf("Operator", op, DslCallStack.Run(this, static parser => parser.ParseUnary(null)));
        }

        return ParseCoalesce("op_absent_coalesce", seed);
    }

    private DslNode ParseCoalesce(string operatorType, DslNode? seed)
    {
        DslNode left = operatorType == "op_absent_coalesce" ? ParseCoalesce("op_empty_coalesce", seed) : ParsePower(seed);
        while (tokens.At(operatorType))
        {
            DslToken op = tokens.Advance();
            DslNode right = operatorType == "op_absent_coalesce" ? ParseCoalesce("op_empty_coalesce", null) : ParsePower(null);
            left = NodeOf("Operator", op, left, right);
        }

        return left;
    }

    private DslNode ParsePower(DslNode? seed)
    {
        DslNode bottom = seed ?? ParsePrecedenceChainEnd();
        if (!tokens.At("op_pow"))
        {
            return bottom;
        }

        DslToken op = tokens.Advance();
        DslNode exponent = tokens.At("op_minus")
            ? NodeOf("Operator", tokens.Advance(), ParseNextPower())
            : ParseNextPower();
        return NodeOf("Operator", op, bottom, exponent);
    }

    private DslNode ParseNextPower()
    {
        return DslCallStack.Run(this, static parser => parser.ParsePower(null));
    }

    private DslNode ParsePrecedenceChainEnd()
    {
        if (!tokens.At("lparen"))
        {
            return ParseMlrvalOrFunction();
        }

        tokens.Advance();
        DslNode inner = ParseRvalue();
        tokens.Expect("rparen");
        return NodeTokenOf("Parenthesized", inner, inner);
    }

    private bool AtRvalueStart()
    {
        string type = tokens.Current.Type;
        return type == "lparen" || PrefixOperators.Contains(type) || LeafNodeTypes.ContainsKey(type) || expressionHandlers.ContainsKey(type);
    }

    /// <summary>Parses FcnArgs: one or more Rvalues separated by commas, with a trailing comma allowed.</summary>
    private DslNode ParseFunctionArguments(DslNode? first)
    {
        List<DslNode> arguments = [first ?? ParseRvalue()];
        while (tokens.Accept("comma") && AtRvalueStart())
        {
            arguments.Add(ParseRvalue());
        }

        return LiteralNode("args", "FcnArgs", arguments);
    }
}
