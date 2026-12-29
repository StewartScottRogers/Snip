using System.Text.Json;

namespace Snip.Mcp;

/// <summary>The arguments object of one tool call, checked against <see cref="InputSchema"/>.</summary>
/// <param name="CommandLine">The command-line arguments, in the upstream's own options.</param>
/// <param name="StandardInput">
/// The text the command reads as standard input, which may be empty; <see langword="null"/> when the call leaves it out.
/// </param>
internal sealed record SnipToolArguments(IReadOnlyList<string> CommandLine, string? StandardInput)
{
    private const string CommandLineProperty = "arguments";
    private const string StandardInputProperty = "standardInput";

    /// <summary>Gets the JSON Schema every Snip tool's arguments object follows.</summary>
    public static JsonElement InputSchema { get; } = JsonElement.Parse(
        $$"""
        {
          "type": "object",
          "properties": {
            "{{CommandLineProperty}}": {
              "type": "array",
              "items": { "type": "string" },
              "description": "The command-line arguments, one per item, exactly as the upstream takes them. No shell reads them, so do not quote them."
            },
            "{{StandardInputProperty}}": {
              "type": "string",
              "description": "Text the command reads as standard input, as if piped to it. \"\" is empty piped input: a search without a path searches it, finds nothing and returns exit code 1. Left out, there is no standard input: a search without a path searches the working folder, a list without a file lists it, fuzzy -f matches the files in it, a csv tool without a file answers as at a terminal where nothing is typed, and a command that reads standard input all the same reads nothing from it."
            }
          },
          "additionalProperties": false
        }
        """);

    /// <summary>Reads a call's arguments object; both properties may be left out, and so may the object.</summary>
    /// <param name="json">The arguments object, or an undefined element when the call has none.</param>
    /// <returns>The arguments.</returns>
    /// <exception cref="FormatException">The arguments do not follow <see cref="InputSchema"/>.</exception>
    public static SnipToolArguments Parse(JsonElement json)
    {
        SnipToolArguments parsed = new([], null);
        if (json.ValueKind == JsonValueKind.Undefined)
        {
            return parsed;
        }

        if (json.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException("the tool's arguments must be a JSON object.");
        }

        foreach (JsonProperty property in json.EnumerateObject())
        {
            parsed = parsed.WithProperty(ReadString(() => property.Name), property.Value);
        }

        return parsed;
    }

    private SnipToolArguments WithProperty(string name, JsonElement value)
    {
        if (name == CommandLineProperty)
        {
            return this with { CommandLine = ReadCommandLine(value) };
        }

        if (name == StandardInputProperty)
        {
            return this with { StandardInput = ReadStandardInput(value) };
        }

        throw new FormatException($"unknown property '{name}'; use '{CommandLineProperty}' and '{StandardInputProperty}'.");
    }

    private static string[] ReadCommandLine(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Array || value.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.String))
        {
            throw new FormatException($"'{CommandLineProperty}' must be an array of strings.");
        }

        return [.. value.EnumerateArray().Select(item => ReadString(() => item.GetString()!))];
    }

    private static string ReadStandardInput(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String)
        {
            throw new FormatException($"'{StandardInputProperty}' must be a string.");
        }

        return ReadString(() => value.GetString()!);
    }

    // System.Text.Json reports an escaped lone surrogate, such as "\ud800", only when the string is read.
    private static string ReadString(Func<string> read)
    {
        try
        {
            return read();
        }
        catch (InvalidOperationException exception)
        {
            throw new FormatException("a string in the tool's arguments is not valid Unicode.", exception);
        }
    }
}
