namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>What <c>mlr stats2 --help</c> prints, measured from mlr 6.24.0.</summary>
internal static class Stats2Usage
{
    /// <summary>The usage text, byte for byte.</summary>
    public const string Text = ""
        + "Usage: mlr stats2 [options]\n"
        + "Computes bivariate statistics for one or more given field-name pairs,\n"
        + "accumulated across the input record stream.\n"
        + "Options:\n"
        + "-a {linreg-ols,corr,...} Names of accumulators: one or more of the listed\n"
        + "                         values.\n"
        + "-f {a,b,c,d}             Value-field name-pairs on which to compute statistics.\n"
        + "                         There must be an even number of names.\n"
        + "-g {e,f,g}               Optional group-by-field names.\n"
        + "-v                       Print additional output for linreg-pca.\n"
        + "-s                       Print iterative stats. Useful in tail -f contexts, in\n"
        + "                         which case please avoid pprint-format output since end\n"
        + "                         of input stream will never be seen. Likewise, if input\n"
        + "                         is coming from `tail -f`, be sure to use\n"
        + "                         `--records-per-batch 1`.\n"
        + "--fit                    Rather than printing regression parameters, applies\n"
        + "                         them to the input data to compute new fit fields. All\n"
        + "                         input records are held in memory until end of input\n"
        + "                         stream. Has effect only for linreg-ols, linreg-pca, and\n"
        + "                         logireg.\n"
        + "-S                       No-op flag for backward compatibility with Miller 5.\n"
        + "-F                       No-op flag for backward compatibility with Miller 5.\n"
        + "-h|--help                Show this message.\n"
        + "Names of accumulators for -a, one or more of:\n"
        + "  linreg-ols Linear regression using ordinary least squares\n"
        + "  linreg-pca Linear regression using principal component analysis\n"
        + "  r2       Quality metric for linreg-ols (linreg-pca emits its own)\n"
        + "  logireg  Logistic regression\n"
        + "  corr     Sample correlation\n"
        + "  cov      Sample covariance\n"
        + "  covx     Sample-covariance matrix\n"
        + "Only one of -s or --fit may be used.\n"
        + "Example: mlr stats2 -a linreg-pca -f x,y\n"
        + "Example: mlr stats2 -a linreg-ols,r2 -f x,y -g size,shape\n"
        + "Example: mlr stats2 -a corr -f x,y\n";
}
