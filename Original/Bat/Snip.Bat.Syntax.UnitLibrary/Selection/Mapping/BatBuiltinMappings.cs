using System.Text;

namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>bat 0.27.0's builtin syntax mapping rules from <c>src/syntax_mapping/builtins/common</c>, the only set a
/// Windows build of bat compiles in (its <c>windows</c> folder is empty), in bat's order: files sorted by name,
/// then each file's targets and globs as written.</summary>
public static class BatBuiltinMappings
{
    private const string Insensitive = "";
    private const string Sensitive = "case-sensitive";
    private const string MapToUnknown = "MappingTarget::MapToUnknown";
    private const string MapExtensionToUnknown = "MappingTarget::MapExtensionToUnknown";

    private static readonly (string Target, string Glob, string Case)[] CommonRules =
    [
        ("Apache Conf", "httpd.conf", Insensitive), // 50-apache.toml
        ("INI", "**/.aws/credentials", Insensitive), // 50-aws-credentials.toml
        ("INI", "**/.aws/config", Insensitive),
        ("Bourne Again Shell (bash)", "**/bat/config", Insensitive), // 50-bat.toml
        ("Python", "BUILD", Sensitive), // 50-bazel.toml
        ("YAML", "CITATION.cff", Insensitive), // 50-citation.toml
        ("Dockerfile", "Containerfile", Insensitive), // 50-container.toml
        ("C++", "*.h", Insensitive), // 50-cpp.toml
        ("YAML", ".clang-format", Insensitive),
        ("YAML", ".clang-tidy", Insensitive),
        ("Diff", "*.debdiff", Insensitive), // 50-diff.toml
        ("XML", "*.csproj", Insensitive), // 50-dotnet-xml.toml
        ("XML", "*.vbproj", Insensitive),
        ("XML", "*.props", Insensitive),
        ("XML", "*.targets", Insensitive),
        ("XML", "*.slnx", Insensitive),
        ("YAML", ".eslintrc", Insensitive), // 50-eslint.toml
        ("F#", "*.fs", Insensitive), // 50-f-sharp.toml
        ("INI", ".boto", Insensitive), // 50-gcloud-cli-config.toml
        ("INI", "**/gcloud/configurations/config_*", Insensitive),
        ("Git Ignore", ".gcloudignore", Insensitive),
        ("Git Config", "${XDG_CONFIG_HOME}/git/config", Insensitive), // 50-git.toml
        ("Git Config", "${HOME}/.config/git/config", Insensitive),
        ("Git Ignore", "${XDG_CONFIG_HOME}/git/ignore", Insensitive),
        ("Git Ignore", "${HOME}/.config/git/ignore", Insensitive),
        ("Git Attributes", "${XDG_CONFIG_HOME}/git/attributes", Insensitive),
        ("Git Attributes", "${HOME}/.config/git/attributes", Insensitive),
        ("JSON", "*.jsonl", Insensitive), // 50-json.toml
        ("JSON", "*.jsonc", Insensitive),
        ("JSON", "*.jsonld", Insensitive),
        ("JSON", "*.geojson", Insensitive),
        ("JSON", "*.ndjson", Insensitive),
        ("JSON", "*.code-workspace", Insensitive),
        ("Makefile", "justfile", Insensitive), // 50-just.toml
        ("Makefile", "Justfile", Insensitive),
        ("Makefile", ".justfile", Insensitive),
        ("Makefile", "*.justfile", Insensitive),
        ("YAML", "**/.kube/config", Insensitive), // 50-kubernetes.toml
        ("Markdown", "*.mkd", Insensitive), // 50-markdown.toml
        ("Scala", "*.mill", Insensitive), // 50-mill.toml
        ("nginx", "nginx.conf", Insensitive), // 50-nginx.toml
        ("nginx", "mime.types", Insensitive),
        ("JSON", "flake.lock", Insensitive), // 50-nix.toml
        ("Lua", "*.nse", Insensitive), // 50-nmap.toml
        ("YAML", ".prettierrc", Insensitive), // 50-prettier.toml
        ("JavaScript (Babel)", "*.pac", Insensitive), // 50-proxy-auto-config.toml
        ("Rust", "*.ron", Insensitive), // 50-ron.toml
        ("JSON", "*.sarif", Insensitive), // 50-sarif.toml
        ("SSH Config", "**/.ssh/**/config", Insensitive), // 50-ssh.toml
        ("YAML", ".yamllint", Insensitive), // 50-yamllint.toml
        ("YAML", "**/yamllint/config", Insensitive),
        ("Git Ignore", ".?*ignore", Insensitive), // 90-ignore-files.toml
        (MapExtensionToUnknown, "*.conf", Insensitive), // 99-unset-ambiguous-extensions.toml
        (MapToUnknown, "build", Insensitive), // 99-unset-ambiguous-filenames.toml
        (MapToUnknown, "rails", Insensitive),
        ("Python", "*.xsh", Insensitive), // xonsh.toml
        ("Python", "*.xonshrc", Insensitive),
    ];

    /// <summary>The common rules, with each <c>${NAME}</c> replaced by its environment variable's value; a rule
    /// naming a variable that is not set is left out, as bat leaves it out.</summary>
    /// <param name="readEnvironmentVariable">Reads an environment variable, returning <see langword="null"/> when it is not set.</param>
    /// <returns>The rules in bat's order.</returns>
    public static IReadOnlyList<SyntaxMappingRule> Common(Func<string, string?> readEnvironmentVariable)
    {
        ArgumentNullException.ThrowIfNull(readEnvironmentVariable);
        List<SyntaxMappingRule> rules = [];
        foreach ((string target, string glob, string caseRule) in CommonRules)
        {
            if (TrySubstitute(glob, readEnvironmentVariable, out string substituted))
            {
                rules.Add(CreateRule(target, substituted, caseRule == Sensitive));
            }
        }

        return rules;
    }

    private static SyntaxMappingRule CreateRule(string target, string glob, bool caseSensitive) => target switch
    {
        MapToUnknown => new SyntaxMappingRule(glob, SyntaxMappingTargetKind.MapToUnknown, null, caseSensitive),
        MapExtensionToUnknown => new SyntaxMappingRule(glob, SyntaxMappingTargetKind.MapExtensionToUnknown, null, caseSensitive),
        _ => new SyntaxMappingRule(glob, SyntaxMappingTargetKind.MapTo, target, caseSensitive),
    };

    private static bool TrySubstitute(string glob, Func<string, string?> readEnvironmentVariable, out string substituted)
    {
        StringBuilder text = new();
        int position = 0;
        int start;
        while ((start = glob.IndexOf("${", position, StringComparison.Ordinal)) >= 0)
        {
            int end = glob.IndexOf('}', start);
            string? value = readEnvironmentVariable(glob[(start + 2)..end]);
            if (value is null)
            {
                substituted = "";
                return false;
            }

            text.Append(glob, position, start - position).Append(value);
            position = end + 1;
        }

        substituted = text.Append(glob, position, glob.Length - position).ToString();
        return true;
    }
}
