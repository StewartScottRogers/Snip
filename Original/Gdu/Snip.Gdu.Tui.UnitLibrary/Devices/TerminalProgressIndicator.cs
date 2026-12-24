namespace Snip.Gdu.Tui.Devices;

/// <summary>The escape sequences gdu writes on standard error for the progress some terminals show on their tab or in the task bar.</summary>
public static class TerminalProgressIndicator
{
    /// <summary>Takes the progress away.</summary>
    public const string Clear = "\e]9;4;0;0\e\\";

    /// <summary>Shows a progress.</summary>
    /// <param name="percentage">From 0 to 100.</param>
    public static string Show(int percentage) => $"\e]9;4;1;{percentage}\e\\";
}
