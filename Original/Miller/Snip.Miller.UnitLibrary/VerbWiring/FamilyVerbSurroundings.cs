using Snip.Miller.Dsl.Functions;
using Snip.Miller.Dsl.Functions.StringFunctions;
using Snip.Miller.Options;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// Makes the <see cref="VerbSurroundings"/> of a run: the DSL's own built-in functions and random numbers, the run's
/// files and standard error, and what the main flags decide.
/// </summary>
internal static class FamilyVerbSurroundings
{
    /// <summary>Makes them from the seams the chain is built with.</summary>
    /// <param name="seams">The main options and what the verbs read and write.</param>
    /// <returns>The surroundings.</returns>
    public static VerbSurroundings Of(MillerVerbSeams seams)
    {
        bool leadingZeroIsOctal = seams.Options.TypeInference == MillerTypeInference.OctalAsInt;
        return new VerbSurroundings
        {
            FindFunction = (name, argumentCount) => FindFunction(seams, name, argumentCount),
            RandomDraws = new FunctionRandomDraws(seams.Dsl.FunctionContext),
            ReadTextFile = path => ReadTextFile(seams, path),
            StandardError = seams.StandardError,
            WarnedUnflattenNames = seams.WarnedUnflattenNames,
            FlattenSeparator = seams.Dsl.Separators.FlattenSeparator,
            InferType = text => MillerValue.InferFromText(text, leadingZeroIsOctal),
        };
    }

    private static VerbBuiltInFunction FindFunction(MillerVerbSeams seams, string name, int argumentCount)
    {
        MillerFunctionResolution resolution = seams.Dsl.Functions.Resolve(name, argumentCount);
        MillerFunction function = resolution.Implementation ?? throw new ArgumentException(resolution.Message, nameof(name));
        return arguments => Call(function, new MillerFunctionCall(name, arguments, seams.Dsl.FunctionContext));
    }

    /// <summary>Calls the function; a regex that does not parse stops the verb, as it stops mlr.</summary>
    private static MillerValue Call(MillerFunction function, MillerFunctionCall call)
    {
        try
        {
            return function(call);
        }
        catch (MillerRegexException exception)
        {
            throw new VerbStoppedException(exception.Message + "\n", exception);
        }
    }

    private static VerbTextFile ReadTextFile(MillerVerbSeams seams, string path)
    {
        MillerFileRead read = seams.ReadFile(path);
        return new VerbTextFile(read.Contents, read.ErrorText);
    }

    /// <summary>The draws of the source <c>urand</c> uses, read at each draw because the context's source can be replaced.</summary>
    private sealed class FunctionRandomDraws(MillerFunctionContext context) : IVerbRandomDraws
    {
        public double NextFloat64() => context.RandomSource.NextFloat64();

        public uint NextUInt32() => context.RandomSource.NextUInt32();

        public long NextInt63() => context.RandomSource.NextInt63();
    }
}
