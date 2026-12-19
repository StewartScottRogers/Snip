namespace Snip.Miller.Verbs.Reshape;

/// <summary>Handles one of a verb's flags: records it in the parse state, taking its value from the cursor if it has one.</summary>
/// <typeparam name="TState">The verb's parse state.</typeparam>
/// <param name="state">The parse state.</param>
/// <param name="option">The flag as written.</param>
/// <param name="cursor">The command line, positioned after the flag.</param>
/// <returns><see langword="null"/>, or mlr's message when the flag is wrong.</returns>
internal delegate string? VerbOptionHandler<in TState>(TState state, string option, VerbArgumentCursor cursor);
