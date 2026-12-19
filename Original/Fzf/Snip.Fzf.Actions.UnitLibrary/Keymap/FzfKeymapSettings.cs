namespace Snip.Fzf.Actions.Keymap;

/// <summary>What besides <c>--bind</c> and <c>--expect</c> shapes fzf 0.76.0's keymap.</summary>
/// <param name="IsWindows">Whether the finder runs on Windows, where <c>ctrl-z</c> has no default.</param>
/// <param name="HasHistory">Whether <c>--history</c> was given, which binds <c>ctrl-p</c> and <c>ctrl-n</c> to <c>prev-history</c> and <c>next-history</c> unless <c>--bind</c> binds them.</param>
/// <param name="EmitsResizeEvents">Whether the renderer raises <c>resize</c>, which then clears the screen before its bound actions.</param>
public sealed record FzfKeymapSettings(bool IsWindows, bool HasHistory, bool EmitsResizeEvents);
