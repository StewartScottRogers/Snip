namespace Snip.Miller.Dsl.Evaluator;

/// <summary>Everything outside the records that <c>put</c> and <c>filter</c> read and write, which the host injects.</summary>
/// <param name="Functions">The built-in functions.</param>
/// <param name="FunctionContext">The seams the built-in functions read: clock, time zones, system, file status.</param>
/// <param name="EnvironmentVariables">The environment <c>ENV</c> reads and writes.</param>
/// <param name="TextOutput">Where <c>print</c> and its kin write.</param>
/// <param name="ProgramFiles">Reads the files <c>-f</c> names.</param>
/// <param name="Separators">The separators the separator variables give.</param>
public sealed record DslVerbEnvironment(
    MillerFunctionRegistry Functions,
    MillerFunctionContext FunctionContext,
    IDslEnvironmentVariables EnvironmentVariables,
    IDslTextOutput TextOutput,
    IDslProgramFileReader ProgramFiles,
    DslSeparators Separators);
