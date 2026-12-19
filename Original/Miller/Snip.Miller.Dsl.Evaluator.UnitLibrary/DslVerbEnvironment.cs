namespace Snip.Miller.Dsl.Evaluator;

/// <summary>Everything outside the records that <c>put</c> and <c>filter</c> read and write, which the host injects.</summary>
/// <param name="Functions">The built-in functions.</param>
/// <param name="FunctionContext">The seams the built-in functions read: clock, time zones, system, file status.</param>
/// <param name="EnvironmentVariables">The environment <c>ENV</c> reads and writes.</param>
/// <param name="TextOutput">Where <c>print</c> and its kin write.</param>
/// <param name="ProgramFiles">Reads the files <c>-f</c> names.</param>
/// <param name="Separators">The separators the separator variables give.</param>
/// <param name="Redirects">Where <c>&gt;</c>, <c>&gt;&gt;</c> and <c>|</c> redirects write, and the record writers for them.</param>
public sealed record DslVerbEnvironment(
    MillerFunctionRegistry Functions,
    MillerFunctionContext FunctionContext,
    IDslEnvironmentVariables EnvironmentVariables,
    IDslTextOutput TextOutput,
    IDslProgramFileReader ProgramFiles,
    DslSeparators Separators,
    DslRedirectSeams Redirects)
{
    /// <summary>Gets the names given to function literals; one instance shared by a whole <c>then</c> chain numbers them as mlr does.</summary>
    public DslFunctionLiteralNames FunctionLiteralNames { get; init; } = new();
}
