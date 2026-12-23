using Snip.Command.Abstractions;

namespace Snip.Bat.UserFiles;

/// <summary>bat's <c>--generate-config-file</c> (<c>generate_config_file</c>, src/bin/bat/config.rs): writes a config file whose
/// options are all commented out, and asks before it replaces one.</summary>
/// <param name="system">The environment.</param>
/// <param name="invocation">The standard streams; the answer is read from standard input.</param>
internal sealed class ConfigFileGenerator(BatSystem system, SnipInvocation invocation)
{
    /// <summary>Writes the config file.</summary>
    /// <exception cref="BatErrorException">The file or its directory cannot be created.</exception>
    public void Generate()
    {
        string path = system.ConfigFile;
        if (system.UserFiles.IsFile(path))
        {
            if (!IsOverwriteConfirmed(path))
            {
                return;
            }
        }
        else
        {
            CreateDirectoryOf(path);
        }

        if (system.UserFiles.Write(path, BatInformationTexts.DefaultConfig) is string error)
        {
            throw new BatErrorException($"Failed to create config file at '{path}': {error}");
        }

        invocation.Output.Write($"Success! Config file written to {path}\n");
    }

    private bool IsOverwriteConfirmed(string path)
    {
        invocation.Output.Write($"A config file already exists at: {path}\nOverwrite? (y/N): ");
        invocation.Output.Flush();
        return string.Equals(invocation.Input.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase);
    }

    private void CreateDirectoryOf(string path)
    {
        string directory = Path.GetDirectoryName(path) ?? throw new BatErrorException($"Unable to write config file to: {path}");
        if (system.UserFiles.CreateDirectory(directory) is string error)
        {
            throw new BatErrorException(error);
        }
    }
}
