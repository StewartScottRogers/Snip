namespace Snip.Eza.Render.Long;

/// <summary>
/// One column of eza's long view, in the order eza 0.23.5 prints them (measured): inode, octal,
/// permissions, links, size, language, code lines, code share, blocks, user, group, flags, security context, the four dates, Git
/// and Git repository. The file name always follows the last column.
/// </summary>
public enum LongColumn
{
    /// <summary><c>-i</c>/<c>--inode</c>: the inode number, right-aligned under <c>inode</c>.</summary>
    Inode,

    /// <summary><c>-o</c>/<c>--octal-permissions</c>: the permission bits in octal, under <c>Octal</c>.</summary>
    Octal,

    /// <summary>The permissions (or Windows attributes), under <c>Permissions</c> (<c>Mode</c> on Windows).</summary>
    Permissions,

    /// <summary><c>-H</c>/<c>--links</c>: the hard link count, right-aligned under <c>Links</c>.</summary>
    Links,

    /// <summary>The file size, right-aligned under <c>Size</c>.</summary>
    Size,

    /// <summary><c>--loc</c>: the language the file's name gives it, under <c>Language</c>.</summary>
    Language,

    /// <summary><c>--loc=lines</c> or <c>both</c>: the lines of code, right-aligned under <c>Code</c>.</summary>
    CodeLines,

    /// <summary><c>--loc=percent</c> or <c>both</c>: the share of the listing's code, right-aligned under <c>Code %</c>.</summary>
    CodePercent,

    /// <summary><c>-S</c>/<c>--blocksize</c>: the allocated size, right-aligned under <c>Blocksize</c>.</summary>
    Blocks,

    /// <summary>The owning user, under <c>User</c>.</summary>
    User,

    /// <summary><c>-g</c>/<c>--group</c>: the owning group, under <c>Group</c>.</summary>
    Group,

    /// <summary><c>-O</c>/<c>--flags</c>: the file flags, under <c>Flags</c>.</summary>
    Flags,

    /// <summary><c>-Z</c>/<c>--context</c>: the security context, under <c>Security Context</c>.</summary>
    SecurityContext,

    /// <summary>The modified time (the default date, or <c>-m</c>), under <c>Date Modified</c>.</summary>
    Modified,

    /// <summary><c>--changed</c>: the status change time, under <c>Date Changed</c>.</summary>
    Changed,

    /// <summary><c>-U</c>/<c>--created</c>: the creation time, under <c>Date Created</c>.</summary>
    Created,

    /// <summary><c>-u</c>/<c>--accessed</c>: the access time, under <c>Date Accessed</c>.</summary>
    Accessed,

    /// <summary><c>--git</c>: the file's Git status, right-aligned under <c>Git</c>.</summary>
    Git,

    /// <summary><c>--git-repos</c>/<c>--git-repos-no-status</c>: a directory's repository, under <c>Git Repo</c>.</summary>
    GitRepo,
}
