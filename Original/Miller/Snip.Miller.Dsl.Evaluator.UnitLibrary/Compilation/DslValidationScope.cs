namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>Where in the program a node stands, as the validator tracks it.</summary>
/// <param name="Kind">The verb the program belongs to.</param>
/// <param name="AtTopLevel">Whether the node is a top-level statement.</param>
/// <param name="InLoop">Whether the node is inside a loop.</param>
/// <param name="InBeginOrEnd">Whether the node is inside a <c>begin</c> or <c>end</c> block.</param>
/// <param name="InFunction">Whether the node is inside a function.</param>
/// <param name="InSubroutine">Whether the node is inside a subroutine.</param>
internal sealed record DslValidationScope(DslProgramKind Kind, bool AtTopLevel, bool InLoop, bool InBeginOrEnd, bool InFunction, bool InSubroutine);
