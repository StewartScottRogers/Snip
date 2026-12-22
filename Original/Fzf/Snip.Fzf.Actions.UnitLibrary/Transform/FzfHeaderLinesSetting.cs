using System.Globalization;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// The number of header lines, zero or more; anything else leaves it. Items that become header lines lose their
/// marks (measured: marking the first item then <c>change-header-lines(1)</c> leaves nothing marked).
/// </summary>
internal sealed class FzfHeaderLinesSetting() : FzfSettingTarget("header-lines")
{
    /// <inheritdoc/>
    public override void Set(FzfActionContext context, string value)
    {
        IFzfSettingsService settings = context.Get<IFzfSettingsService>();
        if (!int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int count) || count < 0 || count == settings.HeaderLines)
        {
            return;
        }

        settings.HeaderLines = count;
        FzfSelection selection = context.Get<FzfSelection>();
        foreach (FzfSessionItem item in selection.Marks.Where(item => item.Index < count))
        {
            selection.Deselect(item);
        }

        context.Get<IFzfSearchSwitches>().SearchAgain();
    }
}
