using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// The fields or template shown, changeable only in a finder started with <c>--with-nth</c> (measured: without it
/// <c>change-with-nth(1)</c> does nothing). An empty value restores the starting one, an invalid one changes nothing,
/// and <c>change-with-nth</c> steps through <c>|</c>-separated values.
/// </summary>
internal sealed class FzfWithNthSetting() : FzfSettingTarget("with-nth")
{
    private readonly FzfValueCycle cycle = new();

    /// <inheritdoc/>
    public override bool CanChange(FzfActionContext context) => context.Get<IFzfSettingsService>().InitialWithNth.Length > 0;

    /// <inheritdoc/>
    public override void Change(FzfActionContext context, FzfBoundAction action)
    {
        IFzfSettingsService settings = context.Get<IFzfSettingsService>();
        Set(context, cycle.Next(action, value => Resolve(settings, value) == settings.WithNth, value => FzfNthExpression.IsTemplate(Resolve(settings, value))));
    }

    /// <inheritdoc/>
    public override void Set(FzfActionContext context, string value)
    {
        IFzfSettingsService settings = context.Get<IFzfSettingsService>();
        string expression = Resolve(settings, value);
        if (expression != settings.WithNth && FzfNthExpression.IsTemplate(expression))
        {
            settings.WithNth = expression;
            context.Get<IFzfSearchSwitches>().SearchAgain();
        }
    }

    private static string Resolve(IFzfSettingsService settings, string value) => value.Length == 0 ? settings.InitialWithNth : value;
}
