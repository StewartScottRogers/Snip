namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>Miller's <c>json_parse</c> and <c>json_stringify</c>.</summary>
internal static class JsonFunctions
{
    /// <summary><c>json_parse</c>: the value a string's JSON text gives; empty comes back as is, anything else that is not a string, or bad JSON, gives error.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The decoded value, or error.</returns>
    public static MillerValue JsonParse(MillerFunctionCall call)
    {
        MillerValue input = call.Arguments[0];
        return input.Kind switch
        {
            MillerValueKind.Empty => input,
            MillerValueKind.String => MillerJsonDecoder.Decode(input.OutputText, call.Context.InferType),
            _ => MillerValue.Error,
        };
    }

    /// <summary><c>json_stringify</c>: the value as JSON text, on one line unless the boolean second argument is true; error for a value that is or holds absent or a funct, or for a non-boolean second argument.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The JSON text as a string, or error.</returns>
    public static MillerValue JsonStringify(MillerFunctionCall call)
    {
        IReadOnlyList<MillerValue> arguments = call.Arguments;
        bool multiline = false;
        if (arguments.Count == 2)
        {
            if (arguments[1].Kind != MillerValueKind.Boolean)
            {
                return MillerValue.Error;
            }

            multiline = arguments[1].BooleanValue;
        }

        string? text = MillerJsonEncoder.Encode(arguments[0], multiline);
        return text is null ? MillerValue.Error : MillerValue.FromString(text);
    }
}
