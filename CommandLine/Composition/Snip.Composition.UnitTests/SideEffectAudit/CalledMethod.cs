namespace Snip.Composition.SideEffectAudit;

/// <summary>A method as an instruction names it.</summary>
/// <param name="Type">The full name of the type that declares it.</param>
/// <param name="Name">Its name.</param>
/// <param name="Parameters">The full names of its parameters' types.</param>
/// <param name="HasThis">Whether it takes an object besides its parameters.</param>
/// <param name="ReturnType">The full name of the type it returns.</param>
/// <param name="StateMachine">The compiler's state machine that this call starts, else null.</param>
internal sealed record CalledMethod(string Type, string Name, string[] Parameters, bool HasThis, string ReturnType, string? StateMachine)
{
    /// <summary>Gets the native function's name when this is a P/Invoke, else null.</summary>
    public string? EntryPoint { get; init; }

    /// <summary>Gets a value indicating whether it returns something.</summary>
    public bool ReturnsValue => ReturnType != "System.Void";

    /// <summary>Gets what tells the method from every other one of the program.</summary>
    public string Key { get; } = $"{Type}::{Name}({string.Join(',', Parameters)})";

    /// <summary>Gets the call as a message shows it: <c>System.IO.File.Delete</c>, or <c>unlink (P/Invoke)</c>.</summary>
    public string Display => EntryPoint is not null ? EntryPoint + " (P/Invoke)" : Name == ".ctor" ? "new " + Type : Type + "." + Name;
}
