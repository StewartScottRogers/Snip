using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// The variables, functions and labels in sight at one point of a program: an immutable chain, innermost first, so a
/// closure keeps the scope it was made in.
/// </summary>
internal sealed class JqScope
{
    private readonly JqScope? parent;
    private readonly string name;
    private readonly int arity;
    private readonly object? payload;

    private JqScope(JqScope? parent, string name, int arity, object? payload)
    {
        this.parent = parent;
        this.name = name;
        this.arity = arity;
        this.payload = payload;
    }

    /// <summary>Gets the scope with nothing in it.</summary>
    public static JqScope Empty { get; } = new(null, string.Empty, -1, null);

    /// <summary>Gets this scope with a variable bound.</summary>
    public JqScope WithVariable(string variable, JqValue value) => new(this, "$" + variable, -1, value);

    /// <summary>Gets this scope with a function defined.</summary>
    public JqScope WithFunction(string function, int functionArity, JqClosure closure) => new(this, function, functionArity, closure);

    /// <summary>Gets this scope with a label, identified by the error value its <c>break</c> raises.</summary>
    public JqScope WithLabel(string label, JqValue token) => new(this, "*label-" + label, -1, token);

    /// <summary>Finds the innermost variable with a name.</summary>
    public bool TryFindVariable(string variable, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out JqValue? value)
    {
        value = Find("$" + variable, -1) as JqValue;
        return value is not null;
    }

    /// <summary>Finds the innermost function with a name and arity.</summary>
    public bool TryFindFunction(string function, int functionArity, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out JqClosure? closure)
    {
        closure = Find(function, functionArity) as JqClosure;
        return closure is not null;
    }

    /// <summary>Finds the token of the innermost label with a name, which compilation has checked is in sight.</summary>
    public JqValue FindLabel(string label) => (JqValue)Find("*label-" + label, -1)!;

    private object? Find(string wanted, int wantedArity)
    {
        for (JqScope? scope = this; scope is not null; scope = scope.parent)
        {
            if (scope.name == wanted && scope.arity == wantedArity)
            {
                return scope.payload;
            }
        }

        return null;
    }
}
