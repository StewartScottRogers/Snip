namespace Snip.Composition.SideEffectAudit;

/// <summary>What <see cref="GateFlow"/> knows of a value on the evaluation stack or in a local variable.</summary>
internal enum IlValueKind
{
    /// <summary>Anything.</summary>
    Unknown,

    /// <summary>The integer <see cref="IlValue.Number"/>, also a Boolean or an enumeration's value.</summary>
    Constant,

    /// <summary>The null reference.</summary>
    Null,

    /// <summary>An object, whichever it is.</summary>
    NotNull,

    /// <summary>The gate's answer: not null when it refuses.</summary>
    Refusal,

    /// <summary>True when the gate refuses.</summary>
    TrueWhenRefused,

    /// <summary>False when the gate refuses.</summary>
    FalseWhenRefused,

    /// <summary>What the caller gave for the parameter <see cref="IlValue.Number"/>, counted from 0 without the object.</summary>
    Parameter,
}

/// <summary>One abstract value.</summary>
/// <param name="Kind">What is known.</param>
/// <param name="Number">The integer of a constant or a parameter's place, else 0.</param>
internal readonly record struct IlValue(IlValueKind Kind, long Number = 0)
{
    /// <summary>Gets the value nothing is known of.</summary>
    public static IlValue Unknown => default;

    /// <summary>Whether this is the constant <paramref name="number"/>.</summary>
    public bool Is(long number) => Kind == IlValueKind.Constant && Number == number;

    /// <summary>Whether this is a constant with none of the bits of <paramref name="mask"/>.</summary>
    public bool HasNone(long mask) => Kind == IlValueKind.Constant && (Number & mask) == 0;
}
