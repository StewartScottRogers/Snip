namespace Snip.Fzf.Terminal.Platform.Windows;

/// <summary>The modes of a Windows console's input (<c>CONIN$</c>) and output (<c>CONOUT$</c>).</summary>
internal interface IConsoleModes
{
    /// <summary>The input mode now.</summary>
    /// <exception cref="IOException">It cannot be read.</exception>
    ConsoleInputModes ReadInputMode();

    /// <summary>The output mode now.</summary>
    /// <exception cref="IOException">It cannot be read.</exception>
    ConsoleOutputModes ReadOutputMode();

    /// <summary>Sets the input mode and returns whether the console took it.</summary>
    bool TrySetInputMode(ConsoleInputModes mode);

    /// <summary>Sets the output mode and returns whether the console took it.</summary>
    bool TrySetOutputMode(ConsoleOutputModes mode);
}
