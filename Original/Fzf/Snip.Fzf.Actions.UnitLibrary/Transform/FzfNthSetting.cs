using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// The fields searched. An empty value restores the starting <c>--nth</c>, an invalid one changes nothing, and
/// <c>change-nth</c> steps through <c>|</c>-separated values (measured from <c>--nth 2</c>:
/// <c>change-nth(1|2|zz||1..)</c> gives <c>..</c>, <c>1</c>, <c>2</c>, <c>..</c>).
/// </summary>
internal sealed class FzfNthSetting() : FzfSettingTarget("nth")
{
    private readonly FzfValueCycle cycle = new();

    /// <inheritdoc/>
    public override void Change(FzfActionContext context, FzfBoundAction action)
    {
        IFzfSettingsService settings = context.Get<IFzfSettingsService>();
        Set(context, cycle.Next(action, value => IsCurrent(settings, Resolve(settings, value)!), value => Resolve(settings, value) is not null));
    }

    /// <inheritdoc/>
    public override void Set(FzfActionContext context, string value)
    {
        IFzfSettingsService settings = context.Get<IFzfSettingsService>();
        if (Resolve(settings, value) is not IReadOnlyList<FzfFieldRange> ranges || IsCurrent(settings, ranges))
        {
            return;
        }

        settings.Nth = FzfNthExpression.TextOf(ranges);
        context.Get<IFzfSearchSwitches>().SearchAgain();
    }

    private static IReadOnlyList<FzfFieldRange>? Resolve(IFzfSettingsService settings, string value) =>
        FzfNthExpression.Ranges(value.Length == 0 ? settings.InitialNth : value);

    private static bool IsCurrent(IFzfSettingsService settings, IReadOnlyList<FzfFieldRange> ranges) =>
        FzfNthExpression.SearchSameFields(FzfNthExpression.Ranges(settings.Nth)!, ranges);
}
