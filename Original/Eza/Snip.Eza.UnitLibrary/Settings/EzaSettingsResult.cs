namespace Snip.Eza.Settings;

/// <summary>The settings of one run, or the error eza ends with before listing anything.</summary>
/// <param name="Settings">The settings, or <see langword="null"/> when eza refuses the options or environment.</param>
/// <param name="ErrorText">The standard error text, with its line feed, or <see langword="null"/>.</param>
/// <param name="ExitCode">0 with settings; eza's exit code otherwise.</param>
internal sealed record EzaSettingsResult(EzaSettings? Settings, string? ErrorText, int ExitCode)
{
    /// <summary>The exit code eza ends with for options that do not combine and for an invalid environment variable.</summary>
    public const int OptionsErrorExitCode = 3;

    /// <summary>Returns a refusal.</summary>
    /// <param name="errorText">The standard error text, with its line feed.</param>
    /// <returns>The result.</returns>
    public static EzaSettingsResult Refuse(string errorText) => new(null, errorText, OptionsErrorExitCode);
}
