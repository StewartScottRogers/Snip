using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>
/// Builds a <see cref="DslProgram"/> from parsed DSL strings, as mlr 6.24.0's CST builder does
/// (<c>pkg/dsl/cst</c>): each string is checked, then its functions, subroutines, <c>begin</c> and
/// <c>end</c> blocks and main statements are compiled into delegates; calls to functions and
/// subroutines are resolved once every string is in.
/// </summary>
internal sealed partial class DslCompiler
{
    /// <summary>
    /// How many levels of nested statements and expressions run between two checks of the call stack
    /// (<see cref="DslCallStack"/>). A program nested less deeply runs without any, but for one at each call
    /// of a function or subroutine; the stack a check leaves free holds this many levels many times over.
    /// </summary>
    private const int LevelsPerStackCheck = 16;

    private readonly DslVerbEnvironment environment;
    private readonly DslProgramKind kind;
    private readonly Dictionary<string, Func<DslNode, DslEvaluable>> expressionCompilers;
    private readonly Dictionary<string, Func<DslNode, DslExecutable>> statementCompilers;
    private readonly Dictionary<string, Func<DslNode, IDslAssignable>> assignableCompilers;
    private readonly Dictionary<string, Action<DslNode>> topLevelCompilers;
    private readonly List<(string Name, int Arity)> functionCallsites = [];
    private readonly List<(string Name, int Arity)> subroutineCallsites = [];

    /// <summary>How many statements and expressions are being compiled around the current one, itself included.</summary>
    private int nesting;

    /// <summary>Initializes a new instance of the <see cref="DslCompiler"/> class.</summary>
    /// <param name="environment">The seams and the built-in functions.</param>
    /// <param name="kind">The verb the program belongs to.</param>
    public DslCompiler(DslVerbEnvironment environment, DslProgramKind kind)
    {
        this.environment = environment;
        this.kind = kind;
        this.expressionCompilers = this.BuildExpressionCompilers();
        this.statementCompilers = this.BuildStatementCompilers();
        this.assignableCompilers = this.BuildAssignableCompilers();
        this.topLevelCompilers = new(StringComparer.Ordinal)
        {
            ["NamedFunctionDefinition"] = this.DefineFunction,
            ["SubroutineDefinition"] = this.DefineSubroutine,
            ["BeginBlock"] = node => this.Program.BeginBlocks.Add(this.CompileBlock(node.Children[0])),
            ["EndBlock"] = node => this.Program.EndBlocks.Add(this.CompileBlock(node.Children[0])),
        };
    }

    /// <summary>Gets the program built so far.</summary>
    public DslProgram Program { get; } = new();

    /// <summary>Checks and compiles one parsed DSL string into the program.</summary>
    /// <param name="root">The string's parsed root, a <c>StatementBlock</c>.</param>
    /// <param name="afterValidation">Runs once the string passes Miller's checks and before it is compiled, where Go prints the <c>-w</c> warnings.</param>
    /// <exception cref="DslValidationException">The string breaks one of the rules Miller checks before building.</exception>
    /// <exception cref="MillerDslException">The string cannot be compiled.</exception>
    public void Ingest(DslNode root, Action afterValidation)
    {
        DslProgramValidator.Validate(root, this.kind);
        afterValidation();
        foreach (DslNode statement in root.Children)
        {
            if (this.topLevelCompilers.TryGetValue(statement.NodeType, out Action<DslNode>? compile))
            {
                compile(statement);
                continue;
            }

            this.Program.AddMainStatement(this.CompileStatement(statement));
        }
    }

    /// <summary>Checks every call of a function or subroutine the program defines against its definition.</summary>
    /// <exception cref="MillerDslException">A call has the wrong number of arguments, or names no subroutine.</exception>
    public void Resolve()
    {
        this.CheckFunctionCallsites();
        this.CheckSubroutineCallsites();
    }

    private void CheckFunctionCallsites()
    {
        foreach ((string name, int arity) in this.functionCallsites)
        {
            if (this.Program.Functions.TryGetValue(name, out DslUserFunction? function) && function.Parameters.Count != arity)
            {
                throw MillerDslException.ForMessage(DescribeArityError("function", name, arity, function.Parameters.Count));
            }
        }
    }

    private void CheckSubroutineCallsites()
    {
        foreach ((string name, int arity) in this.subroutineCallsites)
        {
            if (!this.Program.Subroutines.TryGetValue(name, out DslUserSubroutine? subroutine))
            {
                throw MillerDslException.ForMessage("subroutine name not found: " + name);
            }

            if (subroutine.Parameters.Count != arity)
            {
                throw MillerDslException.ForMessage(DescribeArityError("subroutine", name, arity, subroutine.Parameters.Count));
            }
        }
    }

    /// <summary>Compiles an expression.</summary>
    /// <param name="node">The expression's node.</param>
    /// <returns>The evaluable.</returns>
    internal DslEvaluable CompileExpression(DslNode node)
    {
        bool checksStack = this.EnterLevel();
        DslEvaluable evaluable = DslCallStack.Run((Compiler: this, Node: node), static step => step.Compiler.expressionCompilers[step.Node.NodeType](step.Node));
        this.nesting--;
        return checksStack ? CheckingStack(evaluable) : evaluable;
    }

    /// <summary>Compiles a statement.</summary>
    /// <param name="node">The statement's node.</param>
    /// <returns>The executable.</returns>
    internal DslExecutable CompileStatement(DslNode node)
    {
        bool checksStack = this.EnterLevel();
        DslExecutable executable = DslCallStack.Run((Compiler: this, Node: node), static step => step.Compiler.statementCompilers[step.Node.NodeType](step.Node));
        this.nesting--;
        return checksStack ? CheckingStack(executable) : executable;
    }

    /// <summary>Goes one level deeper into the program's nested statements and expressions.</summary>
    /// <returns>Whether what this level compiles to checks the call stack before it runs.</returns>
    private bool EnterLevel()
    {
        this.nesting++;
        return this.nesting % LevelsPerStackCheck == 0;
    }

    private static DslEvaluable CheckingStack(DslEvaluable evaluable) =>
        state => DslCallStack.Run((Evaluable: evaluable, State: state), static step => step.Evaluable(step.State));

    private static DslExecutable CheckingStack(DslExecutable executable) =>
        state => DslCallStack.Run((Executable: executable, State: state), static step => step.Executable(step.State));

    /// <summary>Compiles an assignment target or an <c>unset</c> operand.</summary>
    /// <param name="node">The target's node.</param>
    /// <returns>The assignable.</returns>
    internal IDslAssignable CompileAssignable(DslNode node) =>
        this.assignableCompilers.TryGetValue(node.NodeType, out Func<DslNode, IDslAssignable>? compile)
            ? compile(node)
            : throw MillerDslException.ForMessage("at CST BuildAssignableNode: unhandled AST node " + node.NodeType);

    /// <summary>Compiles a block: a <c>StatementBlockInBraces</c> or a bare <c>StatementBlock</c>.</summary>
    /// <param name="node">The block's node.</param>
    /// <returns>The block.</returns>
    internal DslStatementBlock CompileBlock(DslNode node)
    {
        DslNode block = node.NodeType == "StatementBlockInBraces" ? node.Children[0] : node;
        return new DslStatementBlock([.. block.Children.Select(this.CompileStatement)]);
    }

    private static string DescribeArityError(string what, string name, int arity, int expected) =>
        $"{what} {name} invoked with {arity} argument{(arity == 1 ? string.Empty : "s")}; expected {expected}";

    private static List<DslParameter> ParametersOf(DslNode parameterList) =>
        [.. parameterList.Children.SelectMany(list => list.Children).Select(parameter => new DslParameter(
            parameter.Children[^1].TokenText,
            parameter.Children.Count == 2 ? parameter.Children[0].TokenText : "any"))];

    private void DefineFunction(DslNode node)
    {
        string name = node.TokenText;
        if (MillerFunctionNameTable.TryFind(name, out _))
        {
            throw MillerDslException.ForMessage($"function named \"{name}\" must not override a built-in function of the same name");
        }

        if (this.Program.Functions.ContainsKey(name))
        {
            throw MillerDslException.ForMessage($"function named \"{name}\" has already been defined");
        }

        this.Program.Functions.Add(name, this.BuildFunction(node, name, isFunctionLiteral: false));
    }

    /// <summary>Compiles a function literal (Go's <c>BuildUnnamedUDFNode</c>): named before its body is compiled, it evaluates to its funct value.</summary>
    /// <param name="node">The <c>UnnamedFunctionDefinition</c> node.</param>
    /// <returns>The evaluable.</returns>
    private DslEvaluable CompileFunctionLiteral(DslNode node)
    {
        MillerValue value = this.BuildFunction(node, this.environment.FunctionLiteralNames.Next(), isFunctionLiteral: true).ToValue();
        return _ => value;
    }

    private DslUserFunction BuildFunction(DslNode node, string name, bool isFunctionLiteral)
    {
        string returnType = node.Children.Count == 3 ? node.Children[1].TokenText : "any";
        DslUserFunction function = new(name, ParametersOf(node.Children[0]), returnType, isFunctionLiteral);
        function.Body = this.CompileBlock(node.Children[^1]);
        return function;
    }

    private void DefineSubroutine(DslNode node)
    {
        string name = node.TokenText;
        if (this.Program.Subroutines.ContainsKey(name))
        {
            throw MillerDslException.ForMessage($"subroutine named \"{name}\" has already been defined");
        }

        DslUserSubroutine subroutine = new(name, ParametersOf(node.Children[0]));
        subroutine.Body = this.CompileBlock(node.Children[^1]);
        this.Program.Subroutines.Add(name, subroutine);
    }
}
