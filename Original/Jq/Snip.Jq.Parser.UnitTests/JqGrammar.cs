namespace Snip.Jq.Parser.UnitTests;

/// <summary>
/// The grammar of jq programs: the tokens, precedences and rules of jq-1.8.2's <c>src/parser.y</c> (MIT), without its
/// actions. A token is written as jq names it in a syntax error, and rules keep the order of the file, which numbers them.
/// </summary>
internal static class JqGrammar
{
    /// <summary>The tokens in the order the file declares them, after the three every yacc grammar has.</summary>
    internal static readonly string[] Tokens =
    [
        "end of file", "error", "invalid token",
        .. """
        INVALID_CHARACTER IDENT FIELD BINDING LITERAL FORMAT .. %= == != // as def module import include if then else elif
        reduce foreach end and or try catch label break $__loc__ |= += -= *= /= //= <= >= ?//
        QQSTRING_START QQSTRING_TEXT QQSTRING_INTERP_START QQSTRING_INTERP_END QQSTRING_END
        FUNCDEF '|' ',' '=' '<' '>' '+' '-' '*' '/' '%' NONOPT '?' '.' '[' ';' ':' '(' ')' ']' '{' '}' '$'
        """.Split([' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries),
    ];

    /// <summary>The precedence declarations, the loosest first.</summary>
    internal const string Precedences = """
        precedence FUNCDEF
        right '|'
        left ','
        right //
        nonassoc '=' |= += -= *= /= %= //=
        left or
        left and
        nonassoc != == '<' '>' <= >=
        left '+' '-'
        left '*' '/' '%'
        precedence NONOPT
        precedence '?' '.' '[' FIELD
        precedence try
        precedence catch
        """;

    /// <summary>The rules, one a line; a line starting with <c>|</c> is another rule of the same symbol.</summary>
    internal const string Rules = """
        TopLevel : Module Imports Query
        | Module Imports FuncDefs
        Module : %empty
        | module Query ';'
        Imports : %empty
        | Import Imports
        FuncDefs : %empty
        | FuncDef FuncDefs
        Query : FuncDef Query %prec FUNCDEF
        | Expr as Patterns '|' Query
        | label BINDING '|' Query
        | Query '|' Query
        | Query ',' Query
        | Expr
        Expr : Expr // Expr
        | Expr '=' Expr
        | Expr or Expr
        | Expr and Expr
        | Expr //= Expr
        | Expr |= Expr
        | Expr '+' Expr
        | Expr += Expr
        | Expr '-' Expr
        | Expr -= Expr
        | Expr '*' Expr
        | Expr *= Expr
        | Expr '/' Expr
        | Expr '%' Expr
        | Expr /= Expr
        | Expr %= Expr
        | Expr == Expr
        | Expr != Expr
        | Expr '<' Expr
        | Expr '>' Expr
        | Expr <= Expr
        | Expr >= Expr
        | Term %prec NONOPT
        Import : ImportWhat ';'
        | ImportWhat Query ';'
        ImportWhat : import ImportFrom as BINDING
        | import ImportFrom as IDENT
        | include ImportFrom
        ImportFrom : String
        FuncDef : def IDENT ':' Query ';'
        | def IDENT '(' Params ')' ':' Query ';'
        Params : Param
        | Params ';' Param
        Param : BINDING
        | IDENT
        StringStart : FORMAT QQSTRING_START
        | QQSTRING_START
        String : StringStart QQString QQSTRING_END
        QQString : %empty
        | QQString QQSTRING_TEXT
        | QQString QQSTRING_INTERP_START Query QQSTRING_INTERP_END
        ElseBody : elif Query then Query ElseBody
        | else Query end
        | end
        Term : '.'
        | ..
        | break BINDING
        | break error
        | Term FIELD '?'
        | FIELD '?'
        | Term '.' String '?'
        | '.' String '?'
        | Term FIELD %prec NONOPT
        | FIELD %prec NONOPT
        | Term '.' String %prec NONOPT
        | '.' String %prec NONOPT
        | '.' error
        | '.' IDENT error
        | Term '[' Query ']' '?'
        | Term '[' Query ']' %prec NONOPT
        | Term '.' '[' Query ']' '?'
        | Term '.' '[' Query ']' %prec NONOPT
        | Term '[' ']' '?'
        | Term '[' ']' %prec NONOPT
        | Term '.' '[' ']' '?'
        | Term '.' '[' ']' %prec NONOPT
        | Term '[' Query ':' Query ']' '?'
        | Term '[' Query ':' ']' '?'
        | Term '[' ':' Query ']' '?'
        | Term '[' Query ':' Query ']' %prec NONOPT
        | Term '[' Query ':' ']' %prec NONOPT
        | Term '[' ':' Query ']' %prec NONOPT
        | Term '?'
        | LITERAL
        | String
        | FORMAT
        | '-' Term
        | '(' Query ')'
        | '[' Query ']'
        | '[' ']'
        | '{' DictPairs '}'
        | reduce Expr as Patterns '(' Query ';' Query ')'
        | foreach Expr as Patterns '(' Query ';' Query ';' Query ')'
        | foreach Expr as Patterns '(' Query ';' Query ')'
        | if Query then Query ElseBody
        | if Query then error
        | try Expr catch Expr
        | try Expr catch error
        | try Expr
        | '$' '$' '$' BINDING
        | BINDING
        | $__loc__
        | IDENT
        | IDENT '(' Args ')'
        | '(' error ')'
        | '[' error ']'
        | Term '[' error ']'
        | '{' error '}'
        Args : Arg
        | Args ';' Arg
        Arg : Query
        RepPatterns : RepPatterns ?// Pattern
        | Pattern
        Patterns : RepPatterns ?// Pattern
        | Pattern
        Pattern : BINDING
        | '[' ArrayPats ']'
        | '{' ObjPats '}'
        ArrayPats : Pattern
        | ArrayPats ',' Pattern
        ObjPats : ObjPat
        | ObjPats ',' ObjPat
        ObjPat : BINDING
        | BINDING ':' Pattern
        | IDENT ':' Pattern
        | Keyword ':' Pattern
        | String ':' Pattern
        | '(' Query ')' ':' Pattern
        | error ':' Pattern
        Keyword : as
        | def
        | module
        | import
        | include
        | if
        | then
        | else
        | elif
        | reduce
        | foreach
        | end
        | and
        | or
        | try
        | catch
        | label
        | break
        DictPairs : %empty
        | DictPair
        | DictPair ',' DictPairs
        DictPair : IDENT ':' DictExpr
        | Keyword ':' DictExpr
        | String ':' DictExpr
        | String
        | BINDING ':' DictExpr
        | BINDING
        | IDENT
        | $__loc__
        | Keyword
        | '(' Query ')' ':' DictExpr
        | error ':' DictExpr
        DictExpr : DictExpr '|' DictExpr
        | Expr
        """;
}
