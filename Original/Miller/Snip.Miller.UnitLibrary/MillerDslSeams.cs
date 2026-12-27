using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Options;

namespace Snip.Miller;

/// <summary>
/// Makes what <c>put</c> and <c>filter</c> run against, one for the whole chain so function literals are numbered as
/// mlr numbers them: the built-in functions over the system's clock, time zones, processes and files, <c>TZ</c> from the environment
/// (where <see cref="MillerRun"/> puts <c>--tz</c>), <c>--seed</c>, the separators the main options give, and the redirect seams.
/// </summary>
internal static class MillerDslSeams
{
    /// <summary>Makes the functions' context.</summary>
    /// <param name="system">The surroundings.</param>
    /// <param name="options">The main options.</param>
    /// <param name="output">Whose standard output <c>fmtnum</c> writes to at once.</param>
    /// <returns>The context.</returns>
    public static MillerFunctionContext FunctionContext(MillerSystem system, MillerOptions options, MillerOutput output)
    {
        MillerFunctionContext context = new(system.Clock, system.TimeZones, system.Processes, system.Files)
        {
            TzEnvironmentValue = system.Environment.Get("TZ"),
            StandardOutput = output.DirectMessages,
            InferType = MillerTypeInferrer.ForProgramText(options),
        };
        if (options.RandomSeed is long seed)
        {
            context.RandomSource = new MillerRandomSource(seed);
        }

        return context;
    }

    /// <summary>Makes the DSL verbs' environment.</summary>
    /// <param name="system">The surroundings.</param>
    /// <param name="options">The main options.</param>
    /// <param name="functions">The built-in functions.</param>
    /// <param name="context">The functions' context.</param>
    /// <param name="output">Where print and its kin write.</param>
    /// <returns>The environment.</returns>
    public static DslVerbEnvironment Environment(MillerSystem system, MillerOptions options, MillerFunctionRegistry functions, MillerFunctionContext context, MillerOutput output)
    {
        MillerRedirectRecordWriters recordWriters = new(options, system.Files.ReadText, new MillerCollectionText(functions, context));
        return new DslVerbEnvironment(
            functions,
            context,
            new MillerTimeZoneVariable(system.Environment, system.TimeZones),
            output,
            system.Files,
            Separators(options),
            new DslRedirectSeams(system.Files, system.Processes, recordWriters));
    }

    private static DslSeparators Separators(MillerOptions options) => new()
    {
        InputFieldSeparator = SeparatorNames.Resolve(options.Reader.Ifs),
        InputPairSeparator = SeparatorNames.Resolve(options.Reader.Ips),
        InputRecordSeparator = SeparatorNames.Resolve(options.Reader.Irs),
        OutputFieldSeparator = SeparatorNames.Resolve(options.Writer.Ofs),
        OutputPairSeparator = SeparatorNames.Resolve(options.Writer.Ops),
        OutputRecordSeparator = SeparatorNames.Resolve(options.Writer.Ors),
        FlattenSeparator = options.Writer.FlattenSeparator,
    };
}
