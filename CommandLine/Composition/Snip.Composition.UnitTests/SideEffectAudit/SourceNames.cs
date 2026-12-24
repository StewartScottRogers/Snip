namespace Snip.Composition.SideEffectAudit;

/// <summary>Finds the method a person wrote behind the names the compiler makes up.</summary>
internal static class SourceNames
{
    /// <summary>Returns <c>Namespace.Type.Method</c> for a method, its lambdas, its local functions and its state machine.</summary>
    /// <param name="type">The full name of the declaring type.</param>
    /// <param name="method">The method's name.</param>
    public static string Of(string type, string method)
    {
        string name = method;
        string[] parts = type.Split('/');
        int kept = parts.Length;
        while (kept > 1 && parts[kept - 1].StartsWith('<'))
        {
            kept--;
            name = Written(name) ?? Written(parts[kept]) ?? name;
        }

        return string.Join('.', parts[..kept]) + "." + (Written(name) ?? name);
    }

    // <Name>b__0 is a lambda in Name, <Name>g__Local|0 a local function and <Name>d__0 a state machine; <<Main>$>g__X nests one.
    private static string? Written(string name)
    {
        int end = name.LastIndexOf('>');
        string written = name.StartsWith('<') && end > 1 ? name[1..end].Trim('<', '>') : string.Empty;
        return written.Length == 0 ? null : written.Split('>')[0];
    }
}
