namespace Snip.Miller;

/// <summary>
/// The flags of each verb of mlr 6.24.0 that has any besides <c>-h</c>, as <c>mlr help --as-json</c> lists them. A wrong flag
/// of a verb is matched against these for the <c>did_you_mean</c> of <c>--errors-json</c>.
/// </summary>
internal static class MillerVerbOptionNames
{
    /// <summary>The flags by verb name, separated by spaces.</summary>
    private static readonly Dictionary<string, string> Flags = new(StringComparer.Ordinal)
    {
        ["bar"] = "-f --lo --hi -w --auto -c -x -b",
        ["bootstrap"] = "-n",
        ["bootstrap-ci"] = "-a -f -g -n -c -i",
        ["case"] = "-k -v -f -u -l -s -t",
        ["cat"] = "-n -N --start --step -g --filename --filenum",
        ["clean-whitespace"] = "-k -v",
        ["count-distinct"] = "-f -g -x -n -o -u",
        ["count"] = "-g -n -o",
        ["count-similar"] = "-g -o",
        ["cut"] = "-f -o -x -r",
        ["decimate"] = "-b -e -g -n",
        ["describe"] = "-n",
        ["fill-down"] = "--all -a -f",
        ["fill-empty"] = "-v -S",
        ["filter"] = "-f -e -s -x -q -S -F -w -W -p -d -D -E -v -X --explain",
        ["flatten"] = "-f -s",
        ["format-values"] = "-i -f -s -n",
        ["fraction"] = "-f -g -p -c",
        ["gap"] = "-g -n",
        ["grep"] = "-i -v -a",
        ["gsub"] = "-f -r -a",
        ["having-fields"] = "--at-least --which-are --at-most --all-matching --any-matching --none-matching",
        ["head"] = "-g -n",
        ["histogram"] = "-f --lo --hi --nbins --auto -o -s",
        ["json-parse"] = "-f -k",
        ["json-stringify"] = "-f --jvstack --no-jvstack",
        ["join"] = "-f -j -l -r --lk --lp --rp --rp-list --np --ul --ur --ignore-empty -s -u --prepipe --prepipex",
        ["least-frequent"] = "-f -n -b -o",
        ["merge-fields"] = "-a -f -r -c -i -o -k -S -F",
        ["most-frequent"] = "-f -n -b -o",
        ["nest"] = "--explode --implode --values --pairs --across-records --across-fields -f -r -o --nested-fs --nested-ps --evar --ivar",
        ["put"] = "-f -e -s -x -q -S -F -w -W -p -d -D -E -v -X --explain",
        ["rank"] = "-f -g --sorted",
        ["rename"] = "-r -g",
        ["reorder"] = "-e -f -r -b -a",
        ["repeat"] = "-n -f",
        ["reshape"] = "-i -r -o -s -S -n",
        ["sample"] = "-g -k",
        ["sec2gmt"] = "-1 -2 -3 -4 -5 -6 -7 -8 -9 --millis --micros --nanos",
        ["seqgen"] = "-f --start --step --stop",
        ["sort"] = "-f -r -c -cr -n -nf -nr -t -b -tr",
        ["sort-within-records"] = "-f -r -n",
        ["sparkline"] = "-f",
        ["sparsify"] = "-s -f",
        ["split"] = "-n -m -g --prefix --suffix --folder -a -v -e -j",
        ["ssub"] = "-f -r -a",
        ["stats1"] = "-a -f --fr --fx -g --gr --gx --grfx -i -s -w -S -F",
        ["stats2"] = "-a -f -g -v -s --fit -S -F",
        ["step"] = "-a -f -g -F -d -o",
        ["sub"] = "-f -r -a",
        ["summary"] = "-a -x --all --transpose",
        ["surv"] = "-d -s",
        ["tail"] = "-g -n",
        ["tee"] = "-a -p",
        ["template"] = "-f -t --fill-with",
        ["top"] = "-f -g -n -a --max --min -F -o",
        ["unflatten"] = "-f -s",
        ["uniq"] = "-g -f -x -c -n -o -a",
        ["unspace"] = "-f -k -v",
        ["unsparsify"] = "--fill-with -f --from-header --only-header",
    };

    /// <summary>Gives a verb's own flags.</summary>
    /// <param name="verb">The verb's name.</param>
    /// <returns>The flags, in mlr's order; none for a verb without flags of its own.</returns>
    public static IReadOnlyList<string> Of(string verb) => Flags.TryGetValue(verb, out string? flags) ? flags.Split(' ') : [];
}
