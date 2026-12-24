using Snip.Ripgrep.Options.Flags;
using Snip.Ripgrep.Searcher.Preprocessing;

namespace Snip.Ripgrep.Logging;

/// <summary>Logs what became of the <c>RIPGREP_CONFIG_PATH</c> file.</summary>
internal static class ConfigStageLog
{
    /// <summary>Writes the messages.</summary>
    /// <param name="log">The log, at the level the command line alone asks for.</param>
    /// <param name="stage">What became of the file.</param>
    /// <param name="variable">The value of <c>RIPGREP_CONFIG_PATH</c>; null when it is not set.</param>
    public static void Write(RipgrepLog log, RipgrepConfigStage stage, string? variable)
    {
        if (stage.IsTurnedOff)
        {
            log.Write(LogSource.ConfigTurnedOff, "not reading config files because --no-config is present");
            return;
        }

        if (variable is null)
        {
            log.Write(LogSource.ConfigVariableNotSet, "RIPGREP_CONFIG_PATH environment variable is not set, therefore not reading any config file");
        }

        if (stage.Arguments is not null)
        {
            log.Write(LogSource.ConfigArguments, $"{variable}: arguments loaded from config file: {RustDebugText.QuoteList(stage.Arguments)}");
        }

        if (stage.Arguments is not { Count: > 0 })
        {
            log.Write(LogSource.NoConfigArguments, "no extra arguments found from configuration file");
        }
    }
}
