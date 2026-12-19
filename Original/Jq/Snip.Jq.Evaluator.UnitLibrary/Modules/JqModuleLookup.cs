namespace Snip.Jq.Evaluator.Modules;

/// <summary>Where <see cref="JqModuleLocator.Find"/> found a module, or the message jq gives when it found none.</summary>
/// <param name="Path">The module's resolved path, or <see langword="null"/> when it was not found.</param>
/// <param name="Error">The message, such as <c>module not found: x</c>, when it was not found.</param>
internal sealed record JqModuleLookup(string? Path, string? Error);
