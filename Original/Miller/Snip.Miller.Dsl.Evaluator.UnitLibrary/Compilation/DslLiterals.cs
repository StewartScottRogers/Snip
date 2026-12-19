using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>
/// Compiles number, boolean, null and bytes literals as mlr 6.24.0 does (<c>pkg/dsl/cst/leaves.go</c>):
/// a number keeps the text it was written with, so <c>0x10</c> prints as <c>0x10</c> and <c>1.50</c> as
/// <c>1.50</c>; a literal Go cannot read as a 64-bit number stops the build with Miller's internal-error line.
/// </summary>
internal static class DslLiterals
{
    /// <summary>Compiles an int literal: decimal, <c>0x</c> hex, <c>0o</c> octal, or octal with a leading zero.</summary>
    /// <param name="text">The literal as written.</param>
    /// <returns>An evaluable giving the int.</returns>
    /// <exception cref="MillerDslException">Go cannot read the literal as an int (<c>008</c>, or too big).</exception>
    public static DslEvaluable CompileInt(string text)
    {
        MillerValue value = MillerValue.InferFromText(text, leadingZeroIsOctal: true);
        if (value.Kind != MillerValueKind.Int || IsBadOctal(text))
        {
            throw new MillerDslException("Internal coding error detected at file leaves.go line 393\n");
        }

        return _ => value;
    }

    /// <summary>Compiles a float literal.</summary>
    /// <param name="text">The literal as written.</param>
    /// <returns>An evaluable giving the float.</returns>
    /// <exception cref="MillerDslException">Go cannot read the literal as a float (out of range).</exception>
    public static DslEvaluable CompileFloat(string text)
    {
        MillerValue value = MillerValue.InferFromText(text);
        if (value.Kind != MillerValueKind.Float)
        {
            throw new MillerDslException("Internal coding error detected at file leaves.go line 410\n");
        }

        return _ => value;
    }

    /// <summary>Compiles <c>true</c> or <c>false</c>.</summary>
    /// <param name="text">The literal.</param>
    /// <returns>An evaluable giving the boolean.</returns>
    public static DslEvaluable CompileBoolean(string text)
    {
        MillerValue value = MillerValue.FromBoolean(text == "true");
        return _ => value;
    }

    /// <summary>Compiles a bytes literal, <c>b"..."</c>, whose escapes give bytes.</summary>
    /// <param name="text">The literal as written.</param>
    /// <returns>An evaluable giving the bytes.</returns>
    public static DslEvaluable CompileBytes(string text)
    {
        string unquoted = DslStringLiterals.StripQuotes(text[1..]);
        MillerValue value = MillerValue.FromBytes(DslStringLiterals.UnbackslashBytes(unquoted));
        return _ => value;
    }

    /// <summary>Gives a constant value as an evaluable.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The evaluable.</returns>
    public static DslEvaluable Constant(MillerValue value) => _ => value;

    private static bool IsBadOctal(string text) =>
        text.Length > 1 && text[0] == '0' && char.IsAsciiDigit(text[1]) && text.AsSpan().ContainsAny('8', '9');
}
