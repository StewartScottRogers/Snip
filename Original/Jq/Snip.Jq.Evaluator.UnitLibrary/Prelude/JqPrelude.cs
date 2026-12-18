using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Parser;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Prelude;

/// <summary>
/// jq-1.8.2's src/builtin.jq, the builtins jq defines in jq itself, compiled once and bound before every program so
/// that the program can call them and path mode can follow them (<c>path(first(.a, .b))</c>). The definitions are
/// builtin.jq's own text, in its order, less those another part of the port owns: <c>halt_error/0</c>,
/// <c>error/1</c>, <c>inputs</c> and <c>debug/1</c> (C builtins and engine intrinsics), <c>_assign</c> and
/// <c>_modify</c> (path mode), <c>abs</c> (Snip.Jq.Builtins.Math), the date
/// family (Snip.Jq.Builtins.Dates), and the string and regex family (Snip.Jq.Builtins.Strings).
/// </summary>
internal static class JqPrelude
{
    /// <summary>The definitions' jq text, translated from jq-1.8.2's src/builtin.jq (MIT).</summary>
    public const string Source = """
        def map(f): [.[] | f];
        def select(f): if f then . else empty end;
        def sort_by(f): _sort_by_impl(map([f]));
        def group_by(f): _group_by_impl(map([f]));
        def unique_by(f): _unique_by_impl(map([f]));
        def max_by(f): _max_by_impl(map([f]));
        def min_by(f): _min_by_impl(map([f]));
        def add(f): reduce f as $x (null; . + $x);
        def add: add(.[]);
        def del(f): delpaths([path(f)]);
        def map_values(f): .[] |= f;
        def recurse(f): def r: ., (f | r); r;
        def recurse(f; cond): def r: ., (f | select(cond) | r); r;
        def recurse: recurse(.[]?);
        def to_entries: [keys_unsorted[] as $k | {key: $k, value: .[$k]}];
        def from_entries: map({ (.key // .Key // .name // .Name):
          if has("value") then .value else .Value end }) | add // {};
        def with_entries(f): to_entries | map(f) | from_entries;
        def reverse: [.[length - 1 - range(0;length)]];
        def indices($i): if type == "array" and ($i|type) == "array" then .[$i]
          elif type == "array" then .[[$i]]
          elif type == "string" and ($i|type) == "string" then _strindices($i)
          else .[$i] end;
        def index($i):   indices($i) | .[0];
        def rindex($i):  indices($i) | .[-1:][0];
        def paths: path(recurse)|select(length > 0);
        def paths(node_filter): path(recurse|select(node_filter))|select(length > 0);
        def isfinite: type == "number" and (isinfinite | not);
        def arrays: select(type == "array");
        def objects: select(type == "object");
        def iterables: select(type|. == "array" or . == "object");
        def booleans: select(type == "boolean");
        def numbers: select(type == "number");
        def normals: select(isnormal);
        def finites: select(isfinite);
        def strings: select(type == "string");
        def nulls: select(. == null);
        def values: select(. != null);
        def scalars: select(type|. != "array" and . != "object");
        def _flatten($x): reduce .[] as $i ([]; if $i | type == "array" and $x != 0 then . + ($i | _flatten($x-1)) else . + [$i] end);
        def flatten($x): if $x < 0 then error("flatten depth must not be negative") else _flatten($x) end;
        def flatten: _flatten(-1);
        def range($x): range(0;$x);
        def while(cond; update):
             def _while:
                 if cond then ., (update | _while) else empty end;
             _while;
        def until(cond; next):
             def _until:
                 if cond then . else (next|_until) end;
             _until;
        def limit($n; expr):
          if $n > 0 then label $out | foreach expr as $item ($n; . - 1; $item, if . <= 0 then break $out else empty end)
          elif $n == 0 then empty
          else error("limit doesn't support negative count") end;
        def skip($n; expr):
          if $n > 0 then foreach expr as $item ($n; . - 1; if . < 0 then $item else empty end)
          elif $n == 0 then expr
          else error("skip doesn't support negative count") end;
        def range($init; $upto; $by):
            if $by > 0 then $init|while(. < $upto; . + $by)
          elif $by < 0 then $init|while(. > $upto; . + $by)
          else empty end;
        def first(g): label $out | g | ., break $out;
        def isempty(g): first((g|false), true);
        def all(generator; condition): isempty(generator|condition and empty);
        def any(generator; condition): isempty(generator|condition or empty)|not;
        def all(condition): all(.[]; condition);
        def any(condition): any(.[]; condition);
        def all: all(.[]; .);
        def any: any(.[]; .);
        def nth($n; g):
          if $n < 0 then error("nth doesn't support negative indices")
          else first(skip($n; g)) end;
        def first: .[0];
        def last: .[-1];
        def nth($n): .[$n];
        def combinations:
            if length == 0 then [] else
                .[0][] as $x
                  | (.[1:] | combinations) as $y
                  | [$x] + $y
            end;
        def combinations(n):
            . as $dot
              | [range(n) | $dot]
              | combinations;
        def transpose: [range(0; map(length)|max // 0) as $i | [.[][$i]]];
        def in(xs): . as $x | xs | has($x);
        def inside(xs): . as $x | xs | contains($x);
        def repeat(exp):
             def _repeat:
                 exp, _repeat;
             _repeat;
        def truncate_stream(stream):
          . as $n | null | stream | . as $input | if (.[0]|length) > $n then setpath([0];$input[0][$n:]) else empty end;
        def fromstream(i): {x: null, e: false} as $init |
          foreach i as $i ($init
          ; if .e then $init else . end
          | if $i|length == 2
            then setpath(["e"]; $i[0]|length==0) | setpath(["x"]+$i[0]; $i[1])
            else setpath(["e"]; $i[0]|length==1) end
          ; if .e then .x else empty end);
        def tostream:
          path(def r: (.[]?|r), .; r) as $p |
          getpath($p) |
          reduce path(.[]?) as $q ([$p, .]; [$p+$q]);
        def walk(f):
          def w:
            if type == "object"
            then map_values(w)
            elif type == "array" then map(w)
            else .
            end
            | f;
          w;
        def pick(pathexps):
          . as $in
          | reduce path(pathexps) as $a (null;
              setpath($a; $in|getpath($a)) );
        def INDEX(stream; idx_expr):
          reduce stream as $row ({}; .[$row|idx_expr|tostring] = $row);
        def INDEX(idx_expr): INDEX(.[]; idx_expr);
        def JOIN($idx; idx_expr):
          [.[] | [., $idx[idx_expr]]];
        def JOIN($idx; stream; idx_expr):
          stream | [., $idx[idx_expr]];
        def JOIN($idx; stream; idx_expr; join_expr):
          stream | [., $idx[idx_expr]] | join_expr;
        def IN(s): any(s == .; .);
        def IN(src; s): any(src == s; .);
        """;

    private static readonly IReadOnlyList<JqFunctionDefinition> Definitions = JqParser.Parse(Source).Program!.Definitions;

    /// <summary>
    /// Gets the definitions a program compiled against a set of builtins can use, in builtin.jq's order: each one
    /// whose calls all reach the engine, those builtins or a definition before it. A definition that needs a builtin
    /// the host did not register (<c>sort_by</c> without <c>_sort_by_impl</c>) is left out, so a call to it is the
    /// compile error jq gives for an undefined function rather than a failure when it runs.
    /// </summary>
    /// <param name="isBuiltin">Whether a name and arity is a function the engine or the catalogue provides.</param>
    /// <returns>The usable definitions and the names they put in sight.</returns>
    public static (IReadOnlyList<JqFunctionDefinition> Definitions, JqNames Names) Bind(Func<string, int, bool> isBuiltin)
    {
        List<JqFunctionDefinition> usable = [];
        JqNames names = JqNames.Empty;
        foreach (JqFunctionDefinition definition in Definitions)
        {
            JqResolver resolver = new(isBuiltin, []);
            JqNames defined = resolver.ResolveDefinition(definition, names);
            if (resolver.Errors.Count == 0)
            {
                usable.Add(definition);
                names = defined;
            }
        }

        return (usable, names);
    }
}
