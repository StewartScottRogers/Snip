namespace Snip.Bat.Themes.Engine;

/// <summary>One scope name, such as <c>keyword.control.rust</c>, held as its dot-separated atoms.</summary>
public sealed class Scope
{
    private readonly string[] atoms;

    private Scope(string[] atoms) => this.atoms = atoms;

    /// <summary>Gets the number of atoms in the scope name.</summary>
    public int AtomCount => atoms.Length;

    /// <summary>Reads a scope name; trailing dots are dropped, as syntect drops them.</summary>
    /// <param name="name">The scope name.</param>
    /// <returns>The scope.</returns>
    public static Scope Parse(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return new Scope(name.TrimEnd('.').Split('.'));
    }

    /// <summary>Tells whether this scope's atoms begin <paramref name="other"/>'s, so the selector <c>keyword</c> matches <c>keyword.control</c> but not <c>keywords</c>.</summary>
    /// <param name="other">The scope to test.</param>
    /// <returns>Whether this scope is a prefix of <paramref name="other"/>.</returns>
    public bool IsPrefixOf(Scope other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return atoms.Length <= other.atoms.Length && atoms.AsSpan().SequenceEqual(other.atoms.AsSpan(0, atoms.Length));
    }

    /// <inheritdoc/>
    public override string ToString() => string.Join('.', atoms);
}
