using System.Text;
using Snip.Globset;

namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>bat 0.27.0's builtin syntax mapping rules, from the folders of <c>src/syntax_mapping/builtins</c> its build
/// script compiles in for each operating system. They are in bat's order: the files of all those folders sorted by name,
/// files of the same name in the order common, unix-family, bsd-family, linux, then each file's targets and globs as written.</summary>
public static class BatBuiltinMappings
{
    private const MappingPlatform Linux = MappingPlatform.Linux;
    private const MappingPlatform MacOS = MappingPlatform.MacOS;
    private const MappingPlatform Unix = Linux | MacOS;
    private const MappingPlatform Every = MappingPlatform.Windows | Unix;

    private const string Insensitive = "";
    private const string Sensitive = "case-sensitive";
    private const string MapToUnknown = "MappingTarget::MapToUnknown";
    private const string MapExtensionToUnknown = "MappingTarget::MapExtensionToUnknown";

    private static readonly (MappingPlatform Platforms, string Target, string Glob, string Case)[] Rules =
    [
        (Every, "Apache Conf", "httpd.conf", Insensitive), // common/50-apache.toml
        (Unix, "Apache Conf", "/etc/apache2/**/*.conf", Insensitive), // unix-family/50-apache.toml
        (Unix, "Apache Conf", "/etc/apache2/sites-*/**/*", Insensitive),
        (Unix, "Apache Conf", "/etc/httpd/conf/**/*.conf", Insensitive),
        (Every, "INI", "**/.aws/credentials", Insensitive), // common/50-aws-credentials.toml
        (Every, "INI", "**/.aws/config", Insensitive),
        (Every, "Bourne Again Shell (bash)", "**/bat/config", Insensitive), // common/50-bat.toml
        (Every, "Python", "BUILD", Sensitive), // common/50-bazel.toml
        (Unix, "INI", "/etc/letsencrypt/renewal/*.conf", Insensitive), // unix-family/50-certbot.toml
        (Every, "YAML", "CITATION.cff", Insensitive), // common/50-citation.toml
        (Every, "Dockerfile", "Containerfile", Insensitive), // common/50-container.toml
        (Linux, "TOML", "/usr/share/containers/**/*.conf", Insensitive), // linux/50-containers.toml
        (Linux, "TOML", "/etc/containers/**/*.conf", Insensitive),
        (Linux, "TOML", "${HOME}/.config/containers/**/*.conf", Insensitive),
        (Linux, "TOML", "${XDG_CONFIG_HOME}/containers/**/*.conf", Insensitive),
        (Every, "C++", "*.h", Insensitive), // common/50-cpp.toml
        (Every, "YAML", ".clang-format", Insensitive),
        (Every, "YAML", ".clang-tidy", Insensitive),
        (Every, "Diff", "*.debdiff", Insensitive), // common/50-diff.toml
        (Linux, "INI", "/etc/dnf/dnf.conf", Insensitive), // linux/50-dnf.toml
        (Linux, "INI", "/etc/yum.repos.d/*.repo", Insensitive),
        (Every, "XML", "*.csproj", Insensitive), // common/50-dotnet-xml.toml
        (Every, "XML", "*.vbproj", Insensitive),
        (Every, "XML", "*.props", Insensitive),
        (Every, "XML", "*.targets", Insensitive),
        (Every, "XML", "*.slnx", Insensitive),
        (Every, "YAML", ".eslintrc", Insensitive), // common/50-eslint.toml
        (Every, "F#", "*.fs", Insensitive), // common/50-f-sharp.toml
        (Unix, "YAML", "fish_history", Insensitive), // unix-family/50-fish-shell.toml
        (Linux, "INI", "*.flatpakref", Insensitive), // linux/50-flatpak.toml
        (Linux, "INI", "*.flatpakrepo", Insensitive),
        (Every, "INI", ".boto", Insensitive), // common/50-gcloud-cli-config.toml
        (Every, "INI", "**/gcloud/configurations/config_*", Insensitive),
        (Every, "Git Ignore", ".gcloudignore", Insensitive),
        (Unix, "INI", "**/ghostty/**/*.ghostty", Insensitive), // unix-family/50-ghostty.toml
        (Unix, "INI", "**/ghostty/themes/*", Insensitive),
        (Every, "Git Config", "${XDG_CONFIG_HOME}/git/config", Insensitive), // common/50-git.toml
        (Every, "Git Config", "${HOME}/.config/git/config", Insensitive),
        (Every, "Git Ignore", "${XDG_CONFIG_HOME}/git/ignore", Insensitive),
        (Every, "Git Ignore", "${HOME}/.config/git/ignore", Insensitive),
        (Every, "Git Attributes", "${XDG_CONFIG_HOME}/git/attributes", Insensitive),
        (Every, "Git Attributes", "${HOME}/.config/git/attributes", Insensitive),
        (Every, "JSON", "*.jsonl", Insensitive), // common/50-json.toml
        (Every, "JSON", "*.jsonc", Insensitive),
        (Every, "JSON", "*.jsonld", Insensitive),
        (Every, "JSON", "*.geojson", Insensitive),
        (Every, "JSON", "*.ndjson", Insensitive),
        (Every, "JSON", "*.code-workspace", Insensitive),
        (Every, "Makefile", "justfile", Insensitive), // common/50-just.toml
        (Every, "Makefile", "Justfile", Insensitive),
        (Every, "Makefile", ".justfile", Insensitive),
        (Every, "Makefile", "*.justfile", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "*.ksh", Insensitive), // unix-family/50-korn-shell.toml
        (Unix, "Bourne Again Shell (bash)", "*.kshrc", Insensitive),
        (Every, "YAML", "**/.kube/config", Insensitive), // common/50-kubernetes.toml
        (Linux, "YAML", "/etc/kubernetes/*.conf", Insensitive), // linux/50-kubernetes.toml
        (Unix, "Email", "/var/spool/mail/*", Insensitive), // unix-family/50-mail-spool.toml
        (Unix, "Email", "/var/mail/*", Insensitive),
        (Every, "Markdown", "*.mkd", Insensitive), // common/50-markdown.toml
        (Every, "Scala", "*.mill", Insensitive), // common/50-mill.toml
        (Every, "nginx", "nginx.conf", Insensitive), // common/50-nginx.toml
        (Every, "nginx", "mime.types", Insensitive),
        (Unix, "nginx", "/etc/nginx/**/*.conf", Insensitive), // unix-family/50-nginx.toml
        (Unix, "nginx", "/etc/nginx/sites-*/**/*", Insensitive),
        (Every, "JSON", "flake.lock", Insensitive), // common/50-nix.toml
        (Every, "Lua", "*.nse", Insensitive), // common/50-nmap.toml
        (MacOS, "Bourne Again Shell (bash)", "/etc/os-release", Insensitive), // bsd-family/50-os-release.toml
        (MacOS, "Bourne Again Shell (bash)", "/var/run/os-release", Insensitive),
        (Linux, "Bourne Again Shell (bash)", "/etc/os-release", Insensitive), // linux/50-os-release.toml
        (Linux, "Bourne Again Shell (bash)", "/usr/lib/os-release", Insensitive),
        (Linux, "Bourne Again Shell (bash)", "/etc/initrd-release", Insensitive),
        (Linux, "Bourne Again Shell (bash)", "/usr/lib/extension-release.d/extension-release.*", Insensitive),
        (Linux, "INI", "/etc/pacman.conf", Insensitive), // linux/50-pacman.toml
        (Linux, "INI", "/usr/share/libalpm/hooks/*.hook", Insensitive),
        (Linux, "INI", "/etc/pacman.d/hooks/*.hook", Insensitive),
        (Linux, "INI", "${PARU_CONF}", Insensitive), // linux/50-paru.toml
        (Linux, "INI", "paru.conf", Insensitive),
        (Linux, "INI", "*.quadlets", Insensitive), // linux/50-podman-quadlet.toml
        (Linux, "INI", "**/containers/systemd/**/*.{container,volume,network,kube,image,build,pod,artifact}", Insensitive),
        (Every, "YAML", ".prettierrc", Insensitive), // common/50-prettier.toml
        (Every, "JavaScript (Babel)", "*.pac", Insensitive), // common/50-proxy-auto-config.toml
        (Every, "Rust", "*.ron", Insensitive), // common/50-ron.toml
        (Every, "JSON", "*.sarif", Insensitive), // common/50-sarif.toml
        (Unix, "Bourne Again Shell (bash)", "/etc/profile", Insensitive), // unix-family/50-shell.toml
        (Unix, "Bourne Again Shell (bash)", "bashrc", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "*.bashrc", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "bash_profile", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "*.bash_profile", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "bash_login", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "*.bash_login", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "bash_logout", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "*.bash_logout", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "zshrc", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "*.zshrc", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "zprofile", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "*.zprofile", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "zlogin", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "*.zlogin", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "zlogout", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "*.zlogout", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "zshenv", Insensitive),
        (Unix, "Bourne Again Shell (bash)", "*.zshenv", Insensitive),
        (Every, "SSH Config", "**/.ssh/**/config", Insensitive), // common/50-ssh.toml
        (Unix, "Syslog", "/var/log/dmesg", Insensitive), // unix-family/50-syslog.toml
        (Linux, "INI", "**/systemd/**/*.conf", Insensitive), // linux/50-systemd.toml
        (Linux, "INI", "**/systemd/**/*.example", Insensitive),
        (Linux, "INI", "*.automount", Insensitive),
        (Linux, "INI", "*.device", Insensitive),
        (Linux, "INI", "*.dnssd", Insensitive),
        (Linux, "INI", "*.link", Insensitive),
        (Linux, "INI", "*.mount", Insensitive),
        (Linux, "INI", "*.netdev", Insensitive),
        (Linux, "INI", "*.network", Insensitive),
        (Linux, "INI", "*.nspawn", Insensitive),
        (Linux, "INI", "*.path", Insensitive),
        (Linux, "INI", "*.service", Insensitive),
        (Linux, "INI", "*.scope", Insensitive),
        (Linux, "INI", "*.slice", Insensitive),
        (Linux, "INI", "*.socket", Insensitive),
        (Linux, "INI", "*.swap", Insensitive),
        (Linux, "INI", "*.target", Insensitive),
        (Linux, "INI", "*.timer", Insensitive),
        (Unix, "INI", "/etc/wireguard/*.conf", Insensitive), // unix-family/50-wireguard.toml
        (Every, "YAML", ".yamllint", Insensitive), // common/50-yamllint.toml
        (Every, "YAML", "**/yamllint/config", Insensitive),
        (Every, "Git Ignore", ".?*ignore", Insensitive), // common/90-ignore-files.toml
        (Every, MapExtensionToUnknown, "*.conf", Insensitive), // common/99-unset-ambiguous-extensions.toml
        (Every, MapToUnknown, "build", Insensitive), // common/99-unset-ambiguous-filenames.toml
        (Every, MapToUnknown, "rails", Insensitive),
        (Every, "Python", "*.xsh", Insensitive), // common/xonsh.toml
        (Every, "Python", "*.xonshrc", Insensitive),
    ];

    /// <summary>The operating system whose rules apply.</summary>
    /// <param name="windows">Whether it is Windows.</param>
    /// <param name="macOS">Whether it is macOS.</param>
    /// <returns>The operating system; Linux when it is neither.</returns>
    public static MappingPlatform PlatformOf(bool windows, bool macOS)
        => windows ? MappingPlatform.Windows : macOS ? MacOS : Linux;

    /// <summary>An operating system's rules, with each <c>${NAME}</c> replaced by its environment variable's value. A rule
    /// naming a variable that is not set, or whose value makes the glob invalid, is left out, as bat leaves it out.</summary>
    /// <param name="platform">The operating system.</param>
    /// <param name="readEnvironmentVariable">Reads an environment variable, returning <see langword="null"/> when it is not set.</param>
    /// <returns>The rules in bat's order.</returns>
    public static IReadOnlyList<SyntaxMappingRule> For(MappingPlatform platform, Func<string, string?> readEnvironmentVariable)
    {
        ArgumentNullException.ThrowIfNull(readEnvironmentVariable);
        List<SyntaxMappingRule> rules = [];
        foreach ((MappingPlatform platforms, string target, string glob, string caseRule) in Rules)
        {
            if ((platforms & platform) != MappingPlatform.None
                && TrySubstitute(glob, readEnvironmentVariable, out string substituted)
                && CreateRuleOrNull(target, substituted, caseRule == Sensitive) is SyntaxMappingRule rule)
            {
                rules.Add(rule);
            }
        }

        return rules;
    }

    private static SyntaxMappingRule? CreateRuleOrNull(string target, string glob, bool caseSensitive)
    {
        try
        {
            return CreateRule(target, glob, caseSensitive);
        }
        catch (GlobSyntaxException)
        {
            return null;
        }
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
