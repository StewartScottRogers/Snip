namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>Every builtin rule bat 0.27.0 compiles in for each operating system, one <c>syntax: glob</c> each, taken from the files in
/// its <c>src/syntax_mapping/builtins</c> in the order its build script merges them.</summary>
internal static class BatRuleFileTexts
{
    public const string Windows = """
        Apache Conf: httpd.conf
        INI: **/.aws/credentials
        INI: **/.aws/config
        Bourne Again Shell (bash): **/bat/config
        Python: BUILD (case-sensitive)
        YAML: CITATION.cff
        Dockerfile: Containerfile
        C++: *.h
        YAML: .clang-format
        YAML: .clang-tidy
        Diff: *.debdiff
        XML: *.csproj
        XML: *.vbproj
        XML: *.props
        XML: *.targets
        XML: *.slnx
        YAML: .eslintrc
        F#: *.fs
        INI: .boto
        INI: **/gcloud/configurations/config_*
        Git Ignore: .gcloudignore
        Git Config: ${XDG_CONFIG_HOME}/git/config
        Git Config: ${HOME}/.config/git/config
        Git Ignore: ${XDG_CONFIG_HOME}/git/ignore
        Git Ignore: ${HOME}/.config/git/ignore
        Git Attributes: ${XDG_CONFIG_HOME}/git/attributes
        Git Attributes: ${HOME}/.config/git/attributes
        JSON: *.jsonl
        JSON: *.jsonc
        JSON: *.jsonld
        JSON: *.geojson
        JSON: *.ndjson
        JSON: *.code-workspace
        Makefile: justfile
        Makefile: Justfile
        Makefile: .justfile
        Makefile: *.justfile
        YAML: **/.kube/config
        Markdown: *.mkd
        Scala: *.mill
        nginx: nginx.conf
        nginx: mime.types
        JSON: flake.lock
        Lua: *.nse
        YAML: .prettierrc
        JavaScript (Babel): *.pac
        Rust: *.ron
        JSON: *.sarif
        SSH Config: **/.ssh/**/config
        YAML: .yamllint
        YAML: **/yamllint/config
        Git Ignore: .?*ignore
        MappingTarget::MapExtensionToUnknown: *.conf
        MappingTarget::MapToUnknown: build
        MappingTarget::MapToUnknown: rails
        Python: *.xsh
        Python: *.xonshrc
        """;

    public const string Linux = """
        Apache Conf: httpd.conf
        Apache Conf: /etc/apache2/**/*.conf
        Apache Conf: /etc/apache2/sites-*/**/*
        Apache Conf: /etc/httpd/conf/**/*.conf
        INI: **/.aws/credentials
        INI: **/.aws/config
        Bourne Again Shell (bash): **/bat/config
        Python: BUILD (case-sensitive)
        INI: /etc/letsencrypt/renewal/*.conf
        YAML: CITATION.cff
        Dockerfile: Containerfile
        TOML: /usr/share/containers/**/*.conf
        TOML: /etc/containers/**/*.conf
        TOML: ${HOME}/.config/containers/**/*.conf
        TOML: ${XDG_CONFIG_HOME}/containers/**/*.conf
        C++: *.h
        YAML: .clang-format
        YAML: .clang-tidy
        Diff: *.debdiff
        INI: /etc/dnf/dnf.conf
        INI: /etc/yum.repos.d/*.repo
        XML: *.csproj
        XML: *.vbproj
        XML: *.props
        XML: *.targets
        XML: *.slnx
        YAML: .eslintrc
        F#: *.fs
        YAML: fish_history
        INI: *.flatpakref
        INI: *.flatpakrepo
        INI: .boto
        INI: **/gcloud/configurations/config_*
        Git Ignore: .gcloudignore
        INI: **/ghostty/**/*.ghostty
        INI: **/ghostty/themes/*
        Git Config: ${XDG_CONFIG_HOME}/git/config
        Git Config: ${HOME}/.config/git/config
        Git Ignore: ${XDG_CONFIG_HOME}/git/ignore
        Git Ignore: ${HOME}/.config/git/ignore
        Git Attributes: ${XDG_CONFIG_HOME}/git/attributes
        Git Attributes: ${HOME}/.config/git/attributes
        JSON: *.jsonl
        JSON: *.jsonc
        JSON: *.jsonld
        JSON: *.geojson
        JSON: *.ndjson
        JSON: *.code-workspace
        Makefile: justfile
        Makefile: Justfile
        Makefile: .justfile
        Makefile: *.justfile
        Bourne Again Shell (bash): *.ksh
        Bourne Again Shell (bash): *.kshrc
        YAML: **/.kube/config
        YAML: /etc/kubernetes/*.conf
        Email: /var/spool/mail/*
        Email: /var/mail/*
        Markdown: *.mkd
        Scala: *.mill
        nginx: nginx.conf
        nginx: mime.types
        nginx: /etc/nginx/**/*.conf
        nginx: /etc/nginx/sites-*/**/*
        JSON: flake.lock
        Lua: *.nse
        Bourne Again Shell (bash): /etc/os-release
        Bourne Again Shell (bash): /usr/lib/os-release
        Bourne Again Shell (bash): /etc/initrd-release
        Bourne Again Shell (bash): /usr/lib/extension-release.d/extension-release.*
        INI: /etc/pacman.conf
        INI: /usr/share/libalpm/hooks/*.hook
        INI: /etc/pacman.d/hooks/*.hook
        INI: ${PARU_CONF}
        INI: paru.conf
        INI: *.quadlets
        INI: **/containers/systemd/**/*.{container,volume,network,kube,image,build,pod,artifact}
        YAML: .prettierrc
        JavaScript (Babel): *.pac
        Rust: *.ron
        JSON: *.sarif
        Bourne Again Shell (bash): /etc/profile
        Bourne Again Shell (bash): bashrc
        Bourne Again Shell (bash): *.bashrc
        Bourne Again Shell (bash): bash_profile
        Bourne Again Shell (bash): *.bash_profile
        Bourne Again Shell (bash): bash_login
        Bourne Again Shell (bash): *.bash_login
        Bourne Again Shell (bash): bash_logout
        Bourne Again Shell (bash): *.bash_logout
        Bourne Again Shell (bash): zshrc
        Bourne Again Shell (bash): *.zshrc
        Bourne Again Shell (bash): zprofile
        Bourne Again Shell (bash): *.zprofile
        Bourne Again Shell (bash): zlogin
        Bourne Again Shell (bash): *.zlogin
        Bourne Again Shell (bash): zlogout
        Bourne Again Shell (bash): *.zlogout
        Bourne Again Shell (bash): zshenv
        Bourne Again Shell (bash): *.zshenv
        SSH Config: **/.ssh/**/config
        Syslog: /var/log/dmesg
        INI: **/systemd/**/*.conf
        INI: **/systemd/**/*.example
        INI: *.automount
        INI: *.device
        INI: *.dnssd
        INI: *.link
        INI: *.mount
        INI: *.netdev
        INI: *.network
        INI: *.nspawn
        INI: *.path
        INI: *.service
        INI: *.scope
        INI: *.slice
        INI: *.socket
        INI: *.swap
        INI: *.target
        INI: *.timer
        INI: /etc/wireguard/*.conf
        YAML: .yamllint
        YAML: **/yamllint/config
        Git Ignore: .?*ignore
        MappingTarget::MapExtensionToUnknown: *.conf
        MappingTarget::MapToUnknown: build
        MappingTarget::MapToUnknown: rails
        Python: *.xsh
        Python: *.xonshrc
        """;

    public const string MacOS = """
        Apache Conf: httpd.conf
        Apache Conf: /etc/apache2/**/*.conf
        Apache Conf: /etc/apache2/sites-*/**/*
        Apache Conf: /etc/httpd/conf/**/*.conf
        INI: **/.aws/credentials
        INI: **/.aws/config
        Bourne Again Shell (bash): **/bat/config
        Python: BUILD (case-sensitive)
        INI: /etc/letsencrypt/renewal/*.conf
        YAML: CITATION.cff
        Dockerfile: Containerfile
        C++: *.h
        YAML: .clang-format
        YAML: .clang-tidy
        Diff: *.debdiff
        XML: *.csproj
        XML: *.vbproj
        XML: *.props
        XML: *.targets
        XML: *.slnx
        YAML: .eslintrc
        F#: *.fs
        YAML: fish_history
        INI: .boto
        INI: **/gcloud/configurations/config_*
        Git Ignore: .gcloudignore
        INI: **/ghostty/**/*.ghostty
        INI: **/ghostty/themes/*
        Git Config: ${XDG_CONFIG_HOME}/git/config
        Git Config: ${HOME}/.config/git/config
        Git Ignore: ${XDG_CONFIG_HOME}/git/ignore
        Git Ignore: ${HOME}/.config/git/ignore
        Git Attributes: ${XDG_CONFIG_HOME}/git/attributes
        Git Attributes: ${HOME}/.config/git/attributes
        JSON: *.jsonl
        JSON: *.jsonc
        JSON: *.jsonld
        JSON: *.geojson
        JSON: *.ndjson
        JSON: *.code-workspace
        Makefile: justfile
        Makefile: Justfile
        Makefile: .justfile
        Makefile: *.justfile
        Bourne Again Shell (bash): *.ksh
        Bourne Again Shell (bash): *.kshrc
        YAML: **/.kube/config
        Email: /var/spool/mail/*
        Email: /var/mail/*
        Markdown: *.mkd
        Scala: *.mill
        nginx: nginx.conf
        nginx: mime.types
        nginx: /etc/nginx/**/*.conf
        nginx: /etc/nginx/sites-*/**/*
        JSON: flake.lock
        Lua: *.nse
        Bourne Again Shell (bash): /etc/os-release
        Bourne Again Shell (bash): /var/run/os-release
        YAML: .prettierrc
        JavaScript (Babel): *.pac
        Rust: *.ron
        JSON: *.sarif
        Bourne Again Shell (bash): /etc/profile
        Bourne Again Shell (bash): bashrc
        Bourne Again Shell (bash): *.bashrc
        Bourne Again Shell (bash): bash_profile
        Bourne Again Shell (bash): *.bash_profile
        Bourne Again Shell (bash): bash_login
        Bourne Again Shell (bash): *.bash_login
        Bourne Again Shell (bash): bash_logout
        Bourne Again Shell (bash): *.bash_logout
        Bourne Again Shell (bash): zshrc
        Bourne Again Shell (bash): *.zshrc
        Bourne Again Shell (bash): zprofile
        Bourne Again Shell (bash): *.zprofile
        Bourne Again Shell (bash): zlogin
        Bourne Again Shell (bash): *.zlogin
        Bourne Again Shell (bash): zlogout
        Bourne Again Shell (bash): *.zlogout
        Bourne Again Shell (bash): zshenv
        Bourne Again Shell (bash): *.zshenv
        SSH Config: **/.ssh/**/config
        Syslog: /var/log/dmesg
        INI: /etc/wireguard/*.conf
        YAML: .yamllint
        YAML: **/yamllint/config
        Git Ignore: .?*ignore
        MappingTarget::MapExtensionToUnknown: *.conf
        MappingTarget::MapToUnknown: build
        MappingTarget::MapToUnknown: rails
        Python: *.xsh
        Python: *.xonshrc
        """;
}
