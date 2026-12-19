namespace Snip.Fzf.Actions.Selection;

/// <summary>Whether the finder is still reading its input, which <c>accept-non-empty</c> asks.</summary>
public interface IFzfSourceProgress
{
    /// <summary>Gets a value indicating whether more records may still arrive.</summary>
    bool IsReading { get; }
}
