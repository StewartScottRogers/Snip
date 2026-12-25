using Snip.Miller.Options;
using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>Infers values from text as mlr's <c>-S</c>, <c>-A</c> and <c>-O</c> say, for everything in a run that does so: the readers, the verbs and the DSL's functions.</summary>
internal static class MillerTypeInferrer
{
    /// <summary>
    /// Gives the function that infers a value from text. It reads <see cref="MillerOptions.TypeInference"/> each time it is called, because a
    /// flag of a later verb (<c>tee -S</c>) still changes it after an earlier verb has been given the function.
    /// </summary>
    /// <param name="options">The main options.</param>
    /// <returns>The function.</returns>
    public static Func<string, MillerValue> For(MillerOptions options) => text => options.TypeInference switch
    {
        MillerTypeInference.StringOnly => MillerValue.FromString(text),
        MillerTypeInference.IntAsFloat => MillerValue.InferFromTextWithIntsAsFloats(text),
        MillerTypeInference.OctalAsInt => MillerValue.InferFromText(text, leadingZeroIsOctal: true),
        _ => MillerValue.InferFromText(text),
    };

    /// <summary>
    /// Gives the function that infers a value from text that is not a whole field: what a DSL function takes apart or cleans, <c>put -s</c> and
    /// a verb's argument. It is that of <see cref="For"/>, except that <c>true</c> and <c>false</c> are booleans, also with <c>-S</c>.
    /// </summary>
    /// <param name="options">The main options.</param>
    /// <returns>The function.</returns>
    public static Func<string, MillerValue> ForProgramText(MillerOptions options)
    {
        Func<string, MillerValue> inferOther = For(options);
        return text => MillerValue.InferBooleanOr(text, inferOther);
    }
}
