using System.Xml.Linq;

namespace Snip.Csvkit.In2csv.Excel;

/// <summary>One relationship of a package part (<c>openpyxl/packaging/relationship.py</c>), its target made absolute.</summary>
/// <param name="Type">The relationship's type URI.</param>
/// <param name="Target">The target's path inside the package.</param>
internal sealed record XlsxRelationship(string Type, string Target)
{
    /// <summary><c>get_rels_path(path)</c>: <c>folder/_rels/name.rels</c>.</summary>
    /// <param name="path">The part's path.</param>
    /// <returns>Its relationships part's path.</returns>
    public static string RelsPath(string path)
    {
        int slash = path.LastIndexOf('/');
        string folder = slash < 0 ? string.Empty : path[..(slash + 1)];
        return folder + "_rels/" + path[(slash + 1)..] + ".rels";
    }

    /// <summary>
    /// <c>get_dependents(archive, filename)</c>, as a dictionary by <c>Id</c>: internal targets joined to the folder
    /// above the <c>_rels</c> folder and normalised, a leading <c>/</c> meaning the package's root.
    /// </summary>
    /// <param name="archive">The package.</param>
    /// <param name="relsPath">The relationships part's path.</param>
    /// <returns>The relationships by identifier.</returns>
    public static Dictionary<string, XlsxRelationship> ReadDependents(XlsxArchive archive, string relsPath)
    {
        XElement root = XlsxXml.Parse(archive.Read(relsPath));
        string parent = Directory(Directory(relsPath));
        Dictionary<string, XlsxRelationship> relationships = new(StringComparer.Ordinal);
        foreach (XElement relationship in XlsxXml.Children(root, "Relationship"))
        {
            relationships[Attribute(relationship, "Id")] = new XlsxRelationship(Attribute(relationship, "Type"), ResolveTarget(relationship, parent));
        }

        return relationships;
    }

    private static string Attribute(XElement element, string name) => (string?)element.Attribute(name) ?? string.Empty;

    /// <summary>An external target as it is; an internal one from the root (a leading <c>/</c>) or joined to the folder.</summary>
    private static string ResolveTarget(XElement relationship, string parent)
    {
        string target = Attribute(relationship, "Target");
        if (Attribute(relationship, "TargetMode") == "External")
        {
            return target;
        }

        return target.StartsWith('/') ? target[1..] : NormalisePath(parent.Length == 0 ? target : parent + "/" + target);
    }

    private static string Directory(string path)
    {
        int slash = path.LastIndexOf('/');
        return slash < 0 ? string.Empty : path[..slash];
    }

    /// <summary><c>posixpath.normpath</c> of a relative path: empty and <c>.</c> parts dropped, <c>..</c> removing the part before it.</summary>
    private static string NormalisePath(string path)
    {
        List<string> parts = [];
        foreach (string part in path.Split('/'))
        {
            AddPart(parts, part);
        }

        return parts.Count == 0 ? "." : string.Join('/', parts);
    }

    private static void AddPart(List<string> parts, string part)
    {
        if (part.Length == 0 || part == ".")
        {
            return;
        }

        if (RemovesThePartBefore(parts, part))
        {
            parts.RemoveAt(parts.Count - 1);
            return;
        }

        parts.Add(part);
    }

    private static bool RemovesThePartBefore(List<string> parts, string part) => part == ".." && parts.Count > 0 && parts[^1] != "..";
}
