namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// The names in sight at one point of a program during compilation: <c>name/arity</c> for a function, <c>$name</c> for
/// a variable, <c>*label-name</c> for a label. An immutable chain, innermost first.
/// </summary>
internal sealed class JqNames
{
    private readonly JqNames? parent;
    private readonly string name;

    private JqNames(JqNames? parent, string name)
    {
        this.parent = parent;
        this.name = name;
    }

    /// <summary>Gets the names in sight at the top of a program: none.</summary>
    public static JqNames Empty { get; } = new(null, string.Empty);

    /// <summary>Gets these names with one more.</summary>
    public JqNames With(string added) => new(this, added);

    /// <summary>Gets whether a name is in sight.</summary>
    public bool Contains(string wanted)
    {
        for (JqNames? names = this; names is not null; names = names.parent)
        {
            if (names.name == wanted)
            {
                return true;
            }
        }

        return false;
    }
}
