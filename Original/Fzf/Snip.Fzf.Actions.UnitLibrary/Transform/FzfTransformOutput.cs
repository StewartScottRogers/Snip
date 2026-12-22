using System.Text;

namespace Snip.Fzf.Actions.Transform;

/// <summary>What a transform's command printed, and the key that ran it.</summary>
/// <param name="Text">The output: its first line, or all of it for a target that takes every line.</param>
/// <param name="PressedCharacter">The character of the key that ran the transform, U+0000 for a key that types none.</param>
internal readonly record struct FzfTransformOutput(string Text, Rune PressedCharacter);
