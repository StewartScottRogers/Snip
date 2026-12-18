namespace Snip.Jq.Evaluator.Modules;

/// <summary>A function a module defines, as an importer sees it: the module's last definition of that name and arity.</summary>
/// <param name="Name">The function's name.</param>
/// <param name="Arity">The number of parameters.</param>
/// <param name="Index">The definition's position among the module's definitions.</param>
/// <param name="Errors">The compile errors of the definition and of every definition it reaches.</param>
internal sealed record JqModuleExport(string Name, int Arity, int Index, IReadOnlyList<JqModuleError> Errors);
