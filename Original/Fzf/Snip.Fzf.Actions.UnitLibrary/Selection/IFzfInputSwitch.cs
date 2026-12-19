namespace Snip.Fzf.Actions.Selection;

/// <summary>Whether the input section is shown (<c>--no-input</c>), which <c>toggle-input</c>, <c>hide-input</c> and <c>show-input</c> change.</summary>
public interface IFzfInputSwitch
{
    /// <summary>Gets or sets a value indicating whether the input section is hidden; the finder redraws and hides or shows the cursor when it changes.</summary>
    bool IsInputHidden { get; set; }
}
