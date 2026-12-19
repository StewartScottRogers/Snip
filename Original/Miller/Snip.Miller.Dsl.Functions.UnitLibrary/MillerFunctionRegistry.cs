namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// The implementations snip has of Miller's built-in functions, keyed by the names in
/// <see cref="MillerFunctionNameTable"/>. Each class folder's registrar adds its own.
/// </summary>
public sealed class MillerFunctionRegistry
{
    private readonly Dictionary<string, MillerFunction> implementations = new(StringComparer.Ordinal);

    /// <summary>Gets the names that have an implementation.</summary>
    public IReadOnlyCollection<string> ImplementedNames => this.implementations.Keys;

    /// <summary>Adds the implementation of the function <paramref name="name"/>.</summary>
    /// <param name="name">A name in <see cref="MillerFunctionNameTable"/>.</param>
    /// <param name="implementation">The implementation.</param>
    /// <exception cref="ArgumentException">The name is not Miller's, or already has an implementation.</exception>
    public void Register(string name, MillerFunction implementation)
    {
        ArgumentNullException.ThrowIfNull(implementation);
        if (!MillerFunctionNameTable.TryFind(name, out _))
        {
            throw new ArgumentException($"'{name}' is not in Miller 6.24.0's function table.", nameof(name));
        }

        if (!this.implementations.TryAdd(name, implementation))
        {
            throw new ArgumentException($"'{name}' already has an implementation.", nameof(name));
        }
    }

    /// <summary>Looks up a call of <paramref name="name"/> with <paramref name="argumentCount"/> arguments.</summary>
    /// <param name="name">The function name, as written in the call.</param>
    /// <param name="argumentCount">The number of arguments in the call.</param>
    /// <returns>
    /// The implementation, or Miller's error for a wrong count, or Miller's error for an unknown name when the name is
    /// not Miller's or this registry holds no implementation of it.
    /// </returns>
    public MillerFunctionResolution Resolve(string name, int argumentCount)
    {
        if (!MillerFunctionNameTable.TryFind(name, out MillerFunctionDescriptor? descriptor))
        {
            return MillerFunctionResolution.UnknownName(name);
        }

        string? countError = descriptor.Arity.DescribeArgumentCountError(name, argumentCount);
        if (countError is not null)
        {
            return MillerFunctionResolution.WrongArgumentCount(descriptor, countError);
        }

        return this.implementations.TryGetValue(name, out MillerFunction? implementation)
            ? MillerFunctionResolution.Resolved(descriptor, implementation)
            : MillerFunctionResolution.UnknownName(name);
    }
}
