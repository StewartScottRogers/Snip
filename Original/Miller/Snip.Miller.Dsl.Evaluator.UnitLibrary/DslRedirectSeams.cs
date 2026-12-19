namespace Snip.Miller.Dsl.Evaluator;

/// <summary>Where redirected output goes: <c>&gt;</c> and <c>&gt;&gt;</c> files, <c>|</c> commands, and the record writers.</summary>
/// <param name="Files">Opens the files.</param>
/// <param name="Pipes">Starts the commands.</param>
/// <param name="RecordWriters">Takes <c>put</c>'s writer flags and makes the record writers.</param>
public sealed record DslRedirectSeams(IDslOutputFiles Files, IDslOutputPipes Pipes, IDslRecordWriters RecordWriters);
