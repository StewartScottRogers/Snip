namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// A name with a declared type (<c>int x</c>, a typed parameter, a function's return type), which
/// refuses a value of another type with mlr 6.24.0's message (<c>pkg/types/mlrval_typing.go</c>).
/// </summary>
internal sealed class DslTypeGate
{
    private static readonly MillerValueKind[] VarKinds =
    [
        MillerValueKind.Int, MillerValueKind.Float, MillerValueKind.Boolean, MillerValueKind.Empty, MillerValueKind.Null,
        MillerValueKind.String, MillerValueKind.Array, MillerValueKind.Map, MillerValueKind.Bytes,
    ];

    private static readonly Dictionary<string, MillerValueKind[]> KindsByTypeName = new(StringComparer.Ordinal)
    {
        ["int"] = [MillerValueKind.Int],
        ["float"] = [MillerValueKind.Float],
        ["num"] = [MillerValueKind.Int, MillerValueKind.Float],
        ["bool"] = [MillerValueKind.Boolean],
        ["str"] = [MillerValueKind.String, MillerValueKind.Empty],
        ["arr"] = [MillerValueKind.Array],
        ["map"] = [MillerValueKind.Map],
        ["bytes"] = [MillerValueKind.Bytes],
        ["funct"] = [MillerValueKind.Function],
        ["var"] = VarKinds,
        ["any"] = [.. VarKinds, MillerValueKind.Absent, MillerValueKind.Error, MillerValueKind.Function],
    };

    private readonly MillerValueKind[] allowedKinds;

    /// <summary>Initializes a new instance of the <see cref="DslTypeGate"/> class.</summary>
    /// <param name="name">The variable's name, or <c>function return value</c>.</param>
    /// <param name="typeName">The declared type: <c>int</c>, <c>float</c>, <c>num</c>, <c>bool</c>, <c>str</c>, <c>arr</c>, <c>map</c>, <c>bytes</c>, <c>funct</c>, <c>var</c> or <c>any</c>.</param>
    public DslTypeGate(string name, string typeName)
    {
        this.Name = name;
        this.TypeName = typeName;
        this.allowedKinds = KindsByTypeName[typeName];
    }

    /// <summary>Gets the variable's name.</summary>
    public string Name { get; }

    /// <summary>Gets the declared type's name.</summary>
    public string TypeName { get; }

    /// <summary>Stops with Miller's message unless <paramref name="value"/> has the declared type.</summary>
    /// <param name="value">The value.</param>
    /// <param name="text">Gives the value's text for the message.</param>
    /// <exception cref="MillerDslException">The value has another type.</exception>
    public void Check(MillerValue value, DslValueText text)
    {
        if (Array.IndexOf(this.allowedKinds, value.Kind) < 0)
        {
            throw new DslRuntimeException($"couldn't assign variable {this.TypeName} {this.Name} from value {value.TypeName} {text.Of(value)}");
        }
    }
}
