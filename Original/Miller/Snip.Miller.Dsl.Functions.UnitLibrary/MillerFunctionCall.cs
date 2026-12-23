namespace Snip.Miller.Dsl.Functions;

/// <summary>One call of a Miller built-in function, as the evaluator hands it to the implementation.</summary>
public sealed class MillerFunctionCall
{
    private static readonly Dictionary<int, MillerFunctionCallback> NoCallbacks = [];

    private readonly IReadOnlyDictionary<int, MillerFunctionCallback> callbacks;

    /// <summary>Initializes a new instance of the <see cref="MillerFunctionCall"/> class for a call with no function-literal argument.</summary>
    /// <param name="name">The function name, as written in the call.</param>
    /// <param name="arguments">The argument values, in order.</param>
    /// <param name="context">The seams the function may read: time, time zones, the system and the file system.</param>
    public MillerFunctionCall(string name, IReadOnlyList<MillerValue> arguments, MillerFunctionContext context)
        : this(name, arguments, NoCallbacks, context)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MillerFunctionCall"/> class.</summary>
    /// <param name="name">The function name, as written in the call.</param>
    /// <param name="arguments">
    /// The argument values, in order; a function argument's place holds its funct value, which the function answers as mlr 6.24.0 does.
    /// </param>
    /// <param name="callbacks">The function-literal arguments, by their index in <paramref name="arguments"/>.</param>
    /// <param name="context">The seams the function may read: time, time zones, the system and the file system.</param>
    public MillerFunctionCall(string name, IReadOnlyList<MillerValue> arguments, IReadOnlyDictionary<int, MillerFunctionCallback> callbacks, MillerFunctionContext context)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(callbacks);
        ArgumentNullException.ThrowIfNull(context);
        this.Name = name;
        this.Arguments = arguments;
        this.callbacks = callbacks;
        this.Context = context;
    }

    /// <summary>Gets the function name, as written in the call.</summary>
    public string Name { get; }

    /// <summary>Gets the argument values, in order.</summary>
    public IReadOnlyList<MillerValue> Arguments { get; }

    /// <summary>Gets the seams the function may read.</summary>
    public MillerFunctionContext Context { get; }

    /// <summary>Finds the function literal passed as the argument at <paramref name="argumentIndex"/>.</summary>
    /// <param name="argumentIndex">The argument's index in <see cref="Arguments"/>.</param>
    /// <param name="callback">The function literal, when that argument is one.</param>
    /// <returns><see langword="true"/> when that argument is a function literal.</returns>
    public bool TryGetCallback(int argumentIndex, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out MillerFunctionCallback? callback) =>
        this.callbacks.TryGetValue(argumentIndex, out callback);
}
