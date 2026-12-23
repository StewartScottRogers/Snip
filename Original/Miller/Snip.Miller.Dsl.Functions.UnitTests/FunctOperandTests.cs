namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// What every built-in function outside the higher-order and typing classes gives when one argument is a funct, measured
/// with mlr 6.24.0: <c>mlr -n put 'end { f = func(a) { return a }; print typeof(f + 1); print f + 1 }'</c>. Each row puts
/// the funct at one position and one other value at every other position, for each value in <see cref="Others"/>. It lists
/// the answers that are not <c>(error)</c>, by the other value's name; a map or an array is listed by its type alone.
/// </summary>
[TestClass]
public sealed class FunctOperandTests
{
    private const string FunctName = "function-literal-000001";

    private static readonly MillerFunctionRegistry Registry = MillerFunctionRegistrars.CreateRegistry();

    private static readonly MillerValue Funct = MillerValue.FromFunction(new object(), FunctName);

    private static readonly (string Name, MillerValue Value)[] Others =
    [
        ("int", MillerValue.FromInt(1)), ("float", MillerValue.FromFloat(2.5)), ("boolean", MillerValue.True), ("empty", MillerValue.Empty),
        ("string", MillerValue.FromString("abc")), ("array", MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromInt(2)])),
        ("map", MapOf("a", MillerValue.FromInt(1))), ("error", MillerValue.Error), ("absent", MillerValue.Absent), ("null", MillerValue.Null),
        ("bytes", MillerValue.FromBytes("ab"u8.ToArray())), ("funct", Funct),
    ];

    [TestMethod]
    [DataRow("bitcount", 1, 0, "")]
    [DataRow("madd", 3, 0, "absent=absent: | null=null:null")]
    [DataRow("madd", 3, 1, "absent=absent: | null=null:null")]
    [DataRow("madd", 3, 2, "absent=absent: | null=null:null")]
    [DataRow("mexp", 3, 0, "absent=absent: | null=null:null")]
    [DataRow("mexp", 3, 1, "absent=absent: | null=null:null")]
    [DataRow("mexp", 3, 2, "absent=absent: | null=null:null")]
    [DataRow("mmul", 3, 0, "absent=absent: | null=null:null")]
    [DataRow("mmul", 3, 1, "absent=absent: | null=null:null")]
    [DataRow("mmul", 3, 2, "absent=absent: | null=null:null")]
    [DataRow("msub", 3, 0, "absent=absent: | null=null:null")]
    [DataRow("msub", 3, 1, "absent=absent: | null=null:null")]
    [DataRow("msub", 3, 2, "absent=absent: | null=null:null")]
    [DataRow("pow", 2, 0, "absent=absent:")]
    [DataRow("pow", 2, 1, "absent=absent:")]
    [DataRow("%", 2, 0, "")]
    [DataRow("%", 2, 1, "")]
    [DataRow("&", 2, 0, "")]
    [DataRow("&", 2, 1, "")]
    [DataRow("*", 2, 0, "")]
    [DataRow("*", 2, 1, "")]
    [DataRow("**", 2, 0, "absent=absent:")]
    [DataRow("**", 2, 1, "absent=absent:")]
    [DataRow("+", 1, 0, "")]
    [DataRow("+", 2, 0, "")]
    [DataRow("+", 2, 1, "")]
    [DataRow("-", 1, 0, "")]
    [DataRow("-", 2, 0, "")]
    [DataRow("-", 2, 1, "")]
    [DataRow(".*", 2, 0, "")]
    [DataRow(".*", 2, 1, "")]
    [DataRow(".+", 2, 0, "")]
    [DataRow(".+", 2, 1, "")]
    [DataRow(".-", 2, 0, "")]
    [DataRow(".-", 2, 1, "")]
    [DataRow("./", 2, 0, "")]
    [DataRow("./", 2, 1, "")]
    [DataRow("/", 2, 0, "")]
    [DataRow("/", 2, 1, "")]
    [DataRow("//", 2, 0, "")]
    [DataRow("//", 2, 1, "")]
    [DataRow("<<", 2, 0, "")]
    [DataRow("<<", 2, 1, "")]
    [DataRow(">>", 2, 0, "")]
    [DataRow(">>", 2, 1, "")]
    [DataRow(">>>", 2, 0, "")]
    [DataRow(">>>", 2, 1, "")]
    [DataRow("^", 2, 0, "")]
    [DataRow("^", 2, 1, "")]
    [DataRow("|", 2, 0, "")]
    [DataRow("|", 2, 1, "")]
    [DataRow("~", 1, 0, "")]
    [DataRow("!", 1, 0, "")]
    [DataRow("!=", 2, 0, "")]
    [DataRow("!=", 2, 1, "")]
    [DataRow("!=~", 2, 0, "empty=bool:false | string=bool:true | absent=absent: | null=null:null")]
    [DataRow("!=~", 2, 1, "absent=absent: | null=null:null")]
    [DataRow("&&", 2, 0, "absent=absent:")]
    [DataRow("&&", 2, 1, "")]
    [DataRow("<", 2, 0, "")]
    [DataRow("<", 2, 1, "")]
    [DataRow("<=", 2, 0, "")]
    [DataRow("<=", 2, 1, "")]
    [DataRow("<=>", 2, 0, "")]
    [DataRow("<=>", 2, 1, "")]
    [DataRow("==", 2, 0, "")]
    [DataRow("==", 2, 1, "")]
    [DataRow("=~", 2, 0, "empty=bool:true | string=bool:false | absent=absent: | null=null:null")]
    [DataRow("=~", 2, 1, "absent=absent: | null=null:null")]
    [DataRow(">", 2, 0, "")]
    [DataRow(">", 2, 1, "")]
    [DataRow(">=", 2, 0, "")]
    [DataRow(">=", 2, 1, "")]
    [DataRow("?:", 3, 0, "")]
    [DataRow("?:", 3, 1, "boolean=funct:FL")]
    [DataRow("?:", 3, 2, "boolean=bool:true")]
    [DataRow("??", 2, 0, "int=funct:FL | float=funct:FL | boolean=funct:FL | empty=funct:FL | string=funct:FL | array=funct:FL | map=funct:FL | error=funct:FL | absent=funct:FL | null=funct:FL | bytes=funct:FL | funct=funct:FL")]
    [DataRow("??", 2, 1, "int=int:1 | float=float:2.5 | boolean=bool:true | empty=empty: | string=string:abc | array=array | map=map | absent=funct:FL | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("???", 2, 0, "int=funct:FL | float=funct:FL | boolean=funct:FL | empty=funct:FL | string=funct:FL | array=funct:FL | map=funct:FL | error=funct:FL | absent=funct:FL | null=funct:FL | bytes=funct:FL | funct=funct:FL")]
    [DataRow("???", 2, 1, "int=int:1 | float=float:2.5 | boolean=bool:true | empty=funct:FL | string=string:abc | array=array | map=map | absent=funct:FL | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("^^", 2, 0, "")]
    [DataRow("^^", 2, 1, "")]
    [DataRow("||", 2, 0, "absent=absent:")]
    [DataRow("||", 2, 1, "boolean=bool:true")]
    [DataRow("append", 2, 0, "")]
    [DataRow("append", 2, 1, "array=array")]
    [DataRow("arrayify", 1, 0, "alone=funct:FL")]
    [DataRow("depth", 1, 0, "")]
    [DataRow("flatten", 2, 0, "int=funct:FL | float=funct:FL | boolean=funct:FL | empty=funct:FL | string=funct:FL | array=funct:FL | map=funct:FL | error=funct:FL | absent=funct:FL | null=funct:FL | bytes=funct:FL | funct=funct:FL")]
    [DataRow("flatten", 2, 1, "int=int:1 | float=float:2.5 | boolean=bool:true | empty=empty: | string=string:abc | absent=absent: | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("flatten", 3, 0, "int=int:1 | float=float:2.5 | boolean=bool:true | empty=empty: | string=string:abc | absent=absent: | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("flatten", 3, 1, "int=int:1 | float=float:2.5 | boolean=bool:true | empty=empty: | string=string:abc | absent=absent: | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("flatten", 3, 2, "int=funct:FL | float=funct:FL | boolean=funct:FL | empty=funct:FL | string=funct:FL | array=funct:FL | map=funct:FL | error=funct:FL | absent=funct:FL | null=funct:FL | bytes=funct:FL | funct=funct:FL")]
    [DataRow("get_keys", 1, 0, "")]
    [DataRow("get_values", 1, 0, "")]
    [DataRow("haskey", 2, 0, "")]
    [DataRow("haskey", 2, 1, "")]
    [DataRow("hasvalue", 2, 0, "")]
    [DataRow("hasvalue", 2, 1, "array=bool:false | map=bool:false")]
    [DataRow("json_parse", 1, 0, "")]
    [DataRow("json_stringify", 1, 0, "")]
    [DataRow("json_stringify", 2, 0, "")]
    [DataRow("json_stringify", 2, 1, "")]
    [DataRow("leafcount", 1, 0, "")]
    [DataRow("length", 1, 0, "alone=int:1")]
    [DataRow("mapdiff", 1, 0, "alone=funct:FL")]
    [DataRow("mapdiff", 2, 0, "")]
    [DataRow("mapdiff", 2, 1, "")]
    [DataRow("mapdiff", 3, 0, "")]
    [DataRow("mapdiff", 3, 1, "")]
    [DataRow("mapdiff", 3, 2, "")]
    [DataRow("mapexcept", 1, 0, "")]
    [DataRow("mapexcept", 2, 0, "")]
    [DataRow("mapexcept", 2, 1, "")]
    [DataRow("mapexcept", 3, 0, "")]
    [DataRow("mapexcept", 3, 1, "")]
    [DataRow("mapexcept", 3, 2, "")]
    [DataRow("mapselect", 1, 0, "")]
    [DataRow("mapselect", 2, 0, "")]
    [DataRow("mapselect", 2, 1, "")]
    [DataRow("mapselect", 3, 0, "")]
    [DataRow("mapselect", 3, 1, "")]
    [DataRow("mapselect", 3, 2, "")]
    [DataRow("mapsum", 1, 0, "alone=funct:FL")]
    [DataRow("mapsum", 2, 0, "")]
    [DataRow("mapsum", 2, 1, "")]
    [DataRow("mapsum", 3, 0, "")]
    [DataRow("mapsum", 3, 1, "")]
    [DataRow("mapsum", 3, 2, "")]
    [DataRow("unflatten", 2, 0, "string=funct:FL")]
    [DataRow("unflatten", 2, 1, "")]
    [DataRow("boolean", 1, 0, "")]
    [DataRow("bytes", 1, 0, "")]
    [DataRow("float", 1, 0, "")]
    [DataRow("fmtifnum", 2, 0, "int=funct:FL | float=funct:FL | boolean=funct:FL | empty=funct:FL | string=funct:FL | array=funct:FL | map=funct:FL | error=funct:FL | absent=funct:FL | null=funct:FL | bytes=funct:FL | funct=funct:FL")]
    [DataRow("fmtifnum", 2, 1, "int=int:1 | float=float:2.5 | boolean=bool:true | empty=empty: | string=string:abc | array=array | map=map | absent=absent: | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("fmtnum", 2, 0, "")]
    [DataRow("fmtnum", 2, 1, "array=array | map=map")]
    [DataRow("hexfmt", 1, 0, "alone=funct:FL")]
    [DataRow("int", 1, 0, "")]
    [DataRow("int", 2, 0, "")]
    [DataRow("int", 2, 1, "")]
    [DataRow("joink", 2, 0, "")]
    [DataRow("joink", 2, 1, "")]
    [DataRow("joinkv", 3, 0, "")]
    [DataRow("joinkv", 3, 1, "")]
    [DataRow("joinkv", 3, 2, "")]
    [DataRow("joinv", 2, 0, "")]
    [DataRow("joinv", 2, 1, "")]
    [DataRow("splita", 2, 0, "string=array")]
    [DataRow("splita", 2, 1, "absent=absent: | null=null:null")]
    [DataRow("splitax", 2, 0, "string=array")]
    [DataRow("splitax", 2, 1, "absent=absent: | null=null:null")]
    [DataRow("splitkv", 3, 0, "")]
    [DataRow("splitkv", 3, 1, "")]
    [DataRow("splitkv", 3, 2, "")]
    [DataRow("splitkvx", 3, 0, "")]
    [DataRow("splitkvx", 3, 1, "")]
    [DataRow("splitkvx", 3, 2, "")]
    [DataRow("splitnv", 2, 0, "")]
    [DataRow("splitnv", 2, 1, "")]
    [DataRow("splitnvx", 2, 0, "")]
    [DataRow("splitnvx", 2, 1, "")]
    [DataRow("string", 1, 0, "alone=string:FL")]
    [DataRow("md5", 1, 0, "")]
    [DataRow("sha1", 1, 0, "")]
    [DataRow("sha256", 1, 0, "")]
    [DataRow("sha512", 1, 0, "")]
    [DataRow("abs", 1, 0, "")]
    [DataRow("acos", 1, 0, "")]
    [DataRow("acosh", 1, 0, "")]
    [DataRow("asin", 1, 0, "")]
    [DataRow("asinh", 1, 0, "")]
    [DataRow("atan", 1, 0, "")]
    [DataRow("atan2", 2, 0, "absent=absent:")]
    [DataRow("atan2", 2, 1, "absent=absent:")]
    [DataRow("atanh", 1, 0, "")]
    [DataRow("cbrt", 1, 0, "")]
    [DataRow("ceil", 1, 0, "")]
    [DataRow("cos", 1, 0, "")]
    [DataRow("cosh", 1, 0, "")]
    [DataRow("erf", 1, 0, "")]
    [DataRow("erfc", 1, 0, "")]
    [DataRow("exp", 1, 0, "")]
    [DataRow("expm1", 1, 0, "")]
    [DataRow("floor", 1, 0, "")]
    [DataRow("invqnorm", 1, 0, "")]
    [DataRow("log", 1, 0, "")]
    [DataRow("log10", 1, 0, "")]
    [DataRow("log1p", 1, 0, "")]
    [DataRow("logifit", 3, 0, "absent=absent: | null=null:null")]
    [DataRow("logifit", 3, 1, "absent=absent: | null=null:null")]
    [DataRow("logifit", 3, 2, "absent=absent: | null=null:null")]
    [DataRow("max", 1, 0, "")]
    [DataRow("max", 2, 0, "null=null:null")]
    [DataRow("max", 2, 1, "null=null:null")]
    [DataRow("max", 3, 0, "null=null:null")]
    [DataRow("max", 3, 1, "null=null:null")]
    [DataRow("max", 3, 2, "null=null:null")]
    [DataRow("min", 1, 0, "")]
    [DataRow("min", 2, 0, "")]
    [DataRow("min", 2, 1, "")]
    [DataRow("min", 3, 0, "")]
    [DataRow("min", 3, 1, "")]
    [DataRow("min", 3, 2, "")]
    [DataRow("qnorm", 1, 0, "")]
    [DataRow("round", 1, 0, "")]
    [DataRow("roundm", 2, 0, "absent=absent:")]
    [DataRow("roundm", 2, 1, "absent=absent:")]
    [DataRow("sgn", 1, 0, "")]
    [DataRow("sin", 1, 0, "")]
    [DataRow("sinh", 1, 0, "")]
    [DataRow("sqrt", 1, 0, "")]
    [DataRow("tan", 1, 0, "")]
    [DataRow("tanh", 1, 0, "")]
    [DataRow("urandelement", 1, 0, "")]
    [DataRow("urandint", 2, 0, "absent=absent: | null=null:null")]
    [DataRow("urandint", 2, 1, "absent=absent: | null=null:null")]
    [DataRow("urandrange", 2, 0, "absent=absent: | null=null:null")]
    [DataRow("urandrange", 2, 1, "absent=absent: | null=null:null")]
    [DataRow("antimode", 1, 0, "")]
    [DataRow("count", 1, 0, "")]
    [DataRow("distinct_count", 1, 0, "")]
    [DataRow("kurtosis", 1, 0, "")]
    [DataRow("maxlen", 1, 0, "")]
    [DataRow("mean", 1, 0, "")]
    [DataRow("meaneb", 1, 0, "")]
    [DataRow("median", 1, 0, "")]
    [DataRow("median", 2, 0, "")]
    [DataRow("median", 2, 1, "absent=absent:")]
    [DataRow("minlen", 1, 0, "")]
    [DataRow("mode", 1, 0, "")]
    [DataRow("null_count", 1, 0, "")]
    [DataRow("percentile", 2, 0, "")]
    [DataRow("percentile", 2, 1, "absent=absent:")]
    [DataRow("percentile", 3, 0, "")]
    [DataRow("percentile", 3, 1, "absent=absent:")]
    [DataRow("percentile", 3, 2, "absent=absent:")]
    [DataRow("percentiles", 2, 0, "")]
    [DataRow("percentiles", 2, 1, "absent=absent:")]
    [DataRow("percentiles", 3, 0, "")]
    [DataRow("percentiles", 3, 1, "absent=absent:")]
    [DataRow("percentiles", 3, 2, "absent=absent:")]
    [DataRow("skewness", 1, 0, "")]
    [DataRow("sort_collection", 1, 0, "")]
    [DataRow("sparkline", 1, 0, "")]
    [DataRow("stddev", 1, 0, "")]
    [DataRow("sum", 1, 0, "")]
    [DataRow("sum2", 1, 0, "")]
    [DataRow("sum3", 1, 0, "")]
    [DataRow("sum4", 1, 0, "")]
    [DataRow("variance", 1, 0, "")]
    [DataRow("base64_decode", 1, 0, "")]
    [DataRow("base64_encode", 1, 0, "")]
    [DataRow("capitalize", 1, 0, "alone=funct:FL")]
    [DataRow("clean_whitespace", 1, 0, "alone=string:FL")]
    [DataRow("collapse_whitespace", 1, 0, "alone=funct:FL")]
    [DataRow("contains", 2, 0, "int=bool:true | float=bool:false | boolean=bool:false | empty=bool:true | string=bool:false | error=bool:false | absent=bool:false | null=bool:false | bytes=bool:false | funct=bool:true")]
    [DataRow("contains", 2, 1, "int=bool:false | float=bool:false | boolean=bool:false | empty=bool:false | string=bool:false | absent=absent: | null=bool:false | bytes=bool:false | funct=bool:true")]
    [DataRow("format", 1, 0, "")]
    [DataRow("format", 2, 0, "")]
    [DataRow("format", 2, 1, "empty=empty: | string=string:abc")]
    [DataRow("format", 3, 0, "")]
    [DataRow("format", 3, 1, "empty=empty: | string=string:abc")]
    [DataRow("format", 3, 2, "empty=empty: | string=string:abc")]
    [DataRow("gssub", 3, 0, "absent=absent:")]
    [DataRow("gssub", 3, 1, "absent=absent:")]
    [DataRow("gssub", 3, 2, "absent=absent:")]
    [DataRow("gsub", 3, 0, "absent=absent:")]
    [DataRow("gsub", 3, 1, "absent=absent:")]
    [DataRow("gsub", 3, 2, "absent=absent:")]
    [DataRow("hex_decode", 1, 0, "")]
    [DataRow("hex_encode", 1, 0, "")]
    [DataRow("index", 2, 0, "int=int:23 | float=int:-1 | boolean=int:-1 | empty=int:1 | string=int:-1 | error=int:-1 | absent=int:-1 | null=int:-1 | bytes=int:-1 | funct=int:1")]
    [DataRow("index", 2, 1, "int=int:-1 | float=int:-1 | boolean=int:-1 | empty=int:-1 | string=int:-1 | absent=absent: | null=int:-1 | bytes=int:-1 | funct=int:1")]
    [DataRow("latin1_to_utf8", 1, 0, "alone=funct:FL")]
    [DataRow("leftpad", 3, 0, "int=string:FL | absent=absent:")]
    [DataRow("leftpad", 3, 1, "absent=absent:")]
    [DataRow("leftpad", 3, 2, "int=string:1 | absent=absent:")]
    [DataRow("lstrip", 1, 0, "alone=funct:FL")]
    [DataRow("regextract", 2, 0, "")]
    [DataRow("regextract", 2, 1, "")]
    [DataRow("regextract_or_else", 3, 0, "")]
    [DataRow("regextract_or_else", 3, 1, "")]
    [DataRow("regextract_or_else", 3, 2, "string=string:abc")]
    [DataRow("rightpad", 3, 0, "int=string:FL | absent=absent:")]
    [DataRow("rightpad", 3, 1, "absent=absent:")]
    [DataRow("rightpad", 3, 2, "int=string:1 | absent=absent:")]
    [DataRow("rstrip", 1, 0, "alone=funct:FL")]
    [DataRow("ssub", 3, 0, "absent=absent:")]
    [DataRow("ssub", 3, 1, "absent=absent:")]
    [DataRow("ssub", 3, 2, "absent=absent:")]
    [DataRow("strip", 1, 0, "alone=funct:FL")]
    [DataRow("strlen", 1, 0, "")]
    [DataRow("strmatch", 2, 0, "empty=bool:true | string=bool:false")]
    [DataRow("strmatch", 2, 1, "")]
    [DataRow("strmatchx", 2, 0, "empty=map | string=map")]
    [DataRow("strmatchx", 2, 1, "")]
    [DataRow("sub", 3, 0, "absent=absent:")]
    [DataRow("sub", 3, 1, "absent=absent:")]
    [DataRow("sub", 3, 2, "absent=absent:")]
    [DataRow("substr", 3, 0, "int=string:u | empty=string:unction-literal-000001 | absent=absent:")]
    [DataRow("substr", 3, 1, "absent=absent:")]
    [DataRow("substr", 3, 2, "absent=absent:")]
    [DataRow("substr0", 3, 0, "int=string:u | empty=string:unction-literal-000001 | absent=absent:")]
    [DataRow("substr0", 3, 1, "absent=absent:")]
    [DataRow("substr0", 3, 2, "absent=absent:")]
    [DataRow("substr1", 3, 0, "int=string:f | empty=string:FL | absent=absent:")]
    [DataRow("substr1", 3, 1, "absent=absent:")]
    [DataRow("substr1", 3, 2, "absent=absent:")]
    [DataRow("tolower", 1, 0, "alone=funct:FL")]
    [DataRow("toupper", 1, 0, "alone=funct:FL")]
    [DataRow("truncate", 2, 0, "absent=absent:")]
    [DataRow("truncate", 2, 1, "absent=absent:")]
    [DataRow("unformat", 2, 0, "")]
    [DataRow("unformat", 2, 1, "")]
    [DataRow("unformatx", 2, 0, "")]
    [DataRow("unformatx", 2, 1, "")]
    [DataRow("utf8_to_latin1", 1, 0, "alone=funct:FL")]
    [DataRow(".", 2, 0, "")]
    [DataRow(".", 2, 1, "map=absent:")]
    [DataRow("stat", 1, 0, "")]
    [DataRow("datediff", 3, 0, "")]
    [DataRow("datediff", 3, 1, "")]
    [DataRow("datediff", 3, 2, "")]
    [DataRow("dhms2fsec", 1, 0, "")]
    [DataRow("dhms2sec", 1, 0, "")]
    [DataRow("fsec2dhms", 1, 0, "")]
    [DataRow("fsec2hms", 1, 0, "")]
    [DataRow("gmt2localtime", 1, 0, "")]
    [DataRow("gmt2localtime", 2, 0, "")]
    [DataRow("gmt2localtime", 2, 1, "")]
    [DataRow("gmt2nsec", 1, 0, "")]
    [DataRow("gmt2sec", 1, 0, "")]
    [DataRow("hms2fsec", 1, 0, "")]
    [DataRow("hms2sec", 1, 0, "")]
    [DataRow("localtime2gmt", 1, 0, "")]
    [DataRow("localtime2gmt", 2, 0, "")]
    [DataRow("localtime2gmt", 2, 1, "")]
    [DataRow("localtime2nsec", 1, 0, "")]
    [DataRow("localtime2nsec", 2, 0, "")]
    [DataRow("localtime2nsec", 2, 1, "")]
    [DataRow("localtime2sec", 1, 0, "")]
    [DataRow("localtime2sec", 2, 0, "")]
    [DataRow("localtime2sec", 2, 1, "")]
    [DataRow("nsec2gmt", 1, 0, "")]
    [DataRow("nsec2gmt", 2, 0, "int=funct:FL | float=funct:FL | boolean=funct:FL | empty=funct:FL | string=funct:FL | array=funct:FL | map=funct:FL | error=funct:FL | absent=funct:FL | null=funct:FL | bytes=funct:FL | funct=funct:FL")]
    [DataRow("nsec2gmt", 2, 1, "float=float:2.5 | boolean=bool:true | empty=empty: | string=string:abc | array=array | map=map | absent=absent: | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("nsec2gmtdate", 1, 0, "alone=funct:FL")]
    [DataRow("nsec2localdate", 1, 0, "alone=funct:FL")]
    [DataRow("nsec2localdate", 2, 0, "int=funct:FL | float=funct:FL | boolean=funct:FL | empty=funct:FL | string=funct:FL | array=funct:FL | map=funct:FL | error=funct:FL | absent=funct:FL | null=funct:FL | bytes=funct:FL | funct=funct:FL")]
    [DataRow("nsec2localdate", 2, 1, "boolean=bool:true | empty=empty: | string=string:abc | array=array | map=map | absent=absent: | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("nsec2localtime", 1, 0, "alone=funct:FL")]
    [DataRow("nsec2localtime", 2, 0, "int=funct:FL | float=funct:FL | boolean=funct:FL | empty=funct:FL | string=funct:FL | array=funct:FL | map=funct:FL | error=funct:FL | absent=funct:FL | null=funct:FL | bytes=funct:FL | funct=funct:FL")]
    [DataRow("nsec2localtime", 2, 1, "float=float:2.5 | boolean=bool:true | empty=empty: | string=string:abc | array=array | map=map | absent=absent: | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("nsec2localtime", 3, 0, "int=funct:FL | float=funct:FL | boolean=funct:FL | empty=funct:FL | string=funct:FL | array=funct:FL | map=funct:FL | error=funct:FL | absent=funct:FL | null=funct:FL | bytes=funct:FL | funct=funct:FL")]
    [DataRow("nsec2localtime", 3, 1, "float=float:2.5 | boolean=bool:true | empty=empty: | string=string:abc | array=array | map=map | absent=absent: | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("nsec2localtime", 3, 2, "float=float:2.5 | boolean=bool:true | empty=empty: | string=string:abc | array=array | map=map | absent=absent: | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("sec2dhms", 1, 0, "")]
    [DataRow("sec2gmt", 1, 0, "alone=funct:FL")]
    [DataRow("sec2gmt", 2, 0, "")]
    [DataRow("sec2gmt", 2, 1, "")]
    [DataRow("sec2gmtdate", 1, 0, "alone=funct:FL")]
    [DataRow("sec2hms", 1, 0, "")]
    [DataRow("sec2localdate", 1, 0, "alone=funct:FL")]
    [DataRow("sec2localdate", 2, 0, "int=funct:FL | float=funct:FL | boolean=funct:FL | empty=funct:FL | string=funct:FL | array=funct:FL | map=funct:FL | error=funct:FL | absent=funct:FL | null=funct:FL | bytes=funct:FL | funct=funct:FL")]
    [DataRow("sec2localdate", 2, 1, "boolean=bool:true | empty=empty: | string=string:abc | array=array | map=map | absent=absent: | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("sec2localtime", 1, 0, "alone=funct:FL")]
    [DataRow("sec2localtime", 2, 0, "int=funct:FL | float=funct:FL | boolean=funct:FL | empty=funct:FL | string=funct:FL | array=funct:FL | map=funct:FL | error=funct:FL | absent=funct:FL | null=funct:FL | bytes=funct:FL | funct=funct:FL")]
    [DataRow("sec2localtime", 2, 1, "boolean=bool:true | empty=empty: | string=string:abc | array=array | map=map | absent=absent: | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("sec2localtime", 3, 0, "int=funct:FL | float=funct:FL | boolean=funct:FL | empty=funct:FL | string=funct:FL | array=funct:FL | map=funct:FL | error=funct:FL | absent=funct:FL | null=funct:FL | bytes=funct:FL | funct=funct:FL")]
    [DataRow("sec2localtime", 3, 1, "boolean=bool:true | empty=empty: | string=string:abc | array=array | map=map | absent=absent: | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("sec2localtime", 3, 2, "boolean=bool:true | empty=empty: | string=string:abc | array=array | map=map | absent=absent: | null=null:null | bytes=bytes:6162 | funct=funct:FL")]
    [DataRow("strfntime", 2, 0, "")]
    [DataRow("strfntime", 2, 1, "empty=empty:")]
    [DataRow("strfntime_local", 2, 0, "")]
    [DataRow("strfntime_local", 2, 1, "empty=empty:")]
    [DataRow("strfntime_local", 3, 0, "")]
    [DataRow("strfntime_local", 3, 1, "empty=empty:")]
    [DataRow("strfntime_local", 3, 2, "")]
    [DataRow("strftime", 2, 0, "")]
    [DataRow("strftime", 2, 1, "empty=empty:")]
    [DataRow("strftime_local", 2, 0, "")]
    [DataRow("strftime_local", 2, 1, "empty=empty:")]
    [DataRow("strftime_local", 3, 0, "")]
    [DataRow("strftime_local", 3, 1, "empty=empty:")]
    [DataRow("strftime_local", 3, 2, "")]
    [DataRow("strpntime", 2, 0, "")]
    [DataRow("strpntime", 2, 1, "")]
    [DataRow("strpntime_local", 2, 0, "")]
    [DataRow("strpntime_local", 2, 1, "")]
    [DataRow("strpntime_local", 3, 0, "")]
    [DataRow("strpntime_local", 3, 1, "")]
    [DataRow("strpntime_local", 3, 2, "")]
    [DataRow("strptime", 2, 0, "")]
    [DataRow("strptime", 2, 1, "")]
    [DataRow("strptime_local", 2, 0, "")]
    [DataRow("strptime_local", 2, 1, "")]
    [DataRow("strptime_local", 3, 0, "")]
    [DataRow("strptime_local", 3, 1, "")]
    [DataRow("strptime_local", 3, 2, "")]
    public void Call_FunctAtOnePosition_GivesMillersAnswers(string name, int arity, int position, string expected)
    {
        IEnumerable<(string Name, MillerValue Value)> others = arity == 1 ? [("alone", Funct)] : Others;
        IEnumerable<string> answers = others
            .Select(other => (other.Name, Answer: Call(name, [.. Enumerable.Range(0, arity).Select(index => index == position ? Funct : other.Value)])))
            .Where(answered => answered.Answer.Kind != MillerValueKind.Error)
            .Select(answered => $"{answered.Name}={Describe(answered.Answer)}");

        Assert.AreEqual(expected, string.Join(" | ", answers).Replace(FunctName, "FL", StringComparison.Ordinal));
    }

    /// <summary>Measured: <c>typeof(append([1], f))</c> and <c>typeof(concat(f, 1))</c> are <c>array</c>; only printing such an array stops mlr.</summary>
    [TestMethod]
    public void AppendAndConcat_Funct_HoldTheFunct()
    {
        MillerValue appended = Call("append", MillerValue.FromArray([MillerValue.FromInt(1)]), Funct);
        MillerValue concatenated = Call("concat", Funct, MillerValue.FromInt(1));

        Assert.AreSame(Funct, appended.ArrayValue[1]);
        Assert.AreSame(Funct, concatenated.ArrayValue[0]);
    }

    /// <summary>Measured: <c>json_stringify([f])</c> and <c>json_stringify({"a": [1, f]}, true)</c> give <c>(error)</c>.</summary>
    [TestMethod]
    public void JsonStringify_CollectionHoldingAFunct_GivesError()
    {
        Assert.AreSame(MillerValue.Error, Call("json_stringify", MillerValue.FromArray([Funct])));
        Assert.AreSame(MillerValue.Error, Call("json_stringify", MapOf("a", MillerValue.FromArray([MillerValue.FromInt(1), Funct])), MillerValue.True));
    }

    /// <summary>Measured: a map's values fold in order, so <c>max</c> gives null for a funct then null, and <c>(error)</c> for null then a funct.</summary>
    [TestMethod]
    public void Max_MapHoldingAFunctAndNull_DependsOnTheirOrder()
    {
        MillerMap functFirst = new();
        functFirst.Put("a", Funct);
        functFirst.Put("b", MillerValue.Null);
        MillerMap nullFirst = new();
        nullFirst.Put("a", MillerValue.Null);
        nullFirst.Put("b", Funct);

        Assert.AreSame(MillerValue.Null, Call("max", MillerValue.FromMap(functFirst)));
        Assert.AreSame(MillerValue.Error, Call("max", MillerValue.FromMap(nullFirst)));
    }

    /// <summary>
    /// Measured: <c>sort</c> and <c>sort_collection</c> both order the types as int, float, bool, empty, string, bytes, array, map,
    /// funct, error, null.
    /// </summary>
    [TestMethod]
    [DataRow("sort")]
    [DataRow("sort_collection")]
    public void Sort_EveryType_PutsBytesAfterStringsAndFunctsAfterMaps(string name)
    {
        MillerValue unsorted = MillerValue.FromArray(
        [
            Funct, MillerValue.FromBytes("zz"u8.ToArray()), MillerValue.Error, MillerValue.Null, MillerValue.FromMap(new MillerMap()), MillerValue.FromArray([]),
            MillerValue.FromString("a"), MillerValue.Empty, MillerValue.True, MillerValue.FromInt(1), MillerValue.FromFloat(2.5),
        ]);

        MillerValue sorted = Call(name, unsorted);

        Assert.AreEqual("int,float,bool,empty,string,bytes,array,map,funct,error,null", string.Join(',', sorted.ArrayValue.Select(element => element.TypeName)));
    }

    /// <summary>Measured: with <c>b = bytes("zz")</c> and <c>c = bytes("aa")</c>, both sorts of <c>[b, c, b, c]</c> give <c>6161,6161,7a7a,7a7a</c>.</summary>
    [TestMethod]
    [DataRow("sort")]
    [DataRow("sort_collection")]
    public void Sort_Bytes_OrdersThemByteByByte(string name)
    {
        MillerValue high = MillerValue.FromBytes("zz"u8.ToArray());
        MillerValue low = MillerValue.FromBytes("aa"u8.ToArray());

        MillerValue sorted = Call(name, MillerValue.FromArray([high, low, high, low]));

        Assert.AreEqual("6161,6161,7a7a,7a7a", string.Join(',', sorted.ArrayValue.Select(element => element.OutputText)));
    }

    private static MillerValue MapOf(string name, MillerValue value)
    {
        MillerMap map = new();
        map.Put(name, value);
        return MillerValue.FromMap(map);
    }

    private static string Describe(MillerValue value) =>
        value.Kind is MillerValueKind.Map or MillerValueKind.Array ? value.TypeName : $"{value.TypeName}:{value.OutputText}";

    private static MillerValue Call(string name, params MillerValue[] arguments) =>
        Registry.Resolve(name, arguments.Length).Implementation!(new MillerFunctionCall(name, arguments, MillerFunctionContextTests.CreateContext()));
}
