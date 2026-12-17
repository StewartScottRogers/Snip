namespace Snip.Jq.Lexer;

/// <summary>
/// The kinds of token jq-1.8.2's <c>src/lexer.l</c> returns; each member names the bison token it stands for.
/// </summary>
public enum JqTokenKind
{
    /// <summary><c>!=</c> (NEQ).</summary>
    NotEqual,

    /// <summary><c>==</c> (EQ).</summary>
    Equal,

    /// <summary><c>as</c> (AS).</summary>
    As,

    /// <summary><c>import</c> (IMPORT).</summary>
    Import,

    /// <summary><c>include</c> (INCLUDE).</summary>
    Include,

    /// <summary><c>module</c> (MODULE).</summary>
    Module,

    /// <summary><c>def</c> (DEF).</summary>
    Def,

    /// <summary><c>if</c> (IF).</summary>
    If,

    /// <summary><c>then</c> (THEN).</summary>
    Then,

    /// <summary><c>else</c> (ELSE).</summary>
    Else,

    /// <summary><c>elif</c> (ELSE_IF).</summary>
    ElseIf,

    /// <summary><c>and</c> (AND).</summary>
    And,

    /// <summary><c>or</c> (OR).</summary>
    Or,

    /// <summary><c>end</c> (END).</summary>
    End,

    /// <summary><c>reduce</c> (REDUCE).</summary>
    Reduce,

    /// <summary><c>foreach</c> (FOREACH).</summary>
    Foreach,

    /// <summary><c>//</c> (DEFINEDOR).</summary>
    DefinedOr,

    /// <summary><c>try</c> (TRY).</summary>
    Try,

    /// <summary><c>catch</c> (CATCH).</summary>
    Catch,

    /// <summary><c>label</c> (LABEL).</summary>
    Label,

    /// <summary><c>break</c> (BREAK).</summary>
    Break,

    /// <summary><c>$__loc__</c> (LOC).</summary>
    Location,

    /// <summary><c>|=</c> (SETPIPE).</summary>
    UpdateAssign,

    /// <summary><c>+=</c> (SETPLUS).</summary>
    AddAssign,

    /// <summary><c>-=</c> (SETMINUS).</summary>
    SubtractAssign,

    /// <summary><c>*=</c> (SETMULT).</summary>
    MultiplyAssign,

    /// <summary><c>/=</c> (SETDIV).</summary>
    DivideAssign,

    /// <summary><c>%=</c> (SETMOD).</summary>
    ModuloAssign,

    /// <summary><c>//=</c> (SETDEFINEDOR).</summary>
    DefinedOrAssign,

    /// <summary><c>&lt;=</c> (LESSEQ).</summary>
    LessOrEqual,

    /// <summary><c>&gt;=</c> (GREATEREQ).</summary>
    GreaterOrEqual,

    /// <summary><c>..</c> (REC).</summary>
    Recurse,

    /// <summary><c>?//</c> (ALTERNATION).</summary>
    Alternation,

    /// <summary><c>.</c>.</summary>
    Dot,

    /// <summary><c>?</c>.</summary>
    Question,

    /// <summary><c>=</c>.</summary>
    Assign,

    /// <summary><c>;</c>.</summary>
    Semicolon,

    /// <summary><c>,</c>.</summary>
    Comma,

    /// <summary><c>:</c>.</summary>
    Colon,

    /// <summary><c>|</c>.</summary>
    Pipe,

    /// <summary><c>+</c>.</summary>
    Plus,

    /// <summary><c>-</c>.</summary>
    Minus,

    /// <summary><c>*</c>.</summary>
    Star,

    /// <summary><c>/</c>.</summary>
    Slash,

    /// <summary><c>%</c>.</summary>
    Percent,

    /// <summary><c>$</c> not followed by a name.</summary>
    Dollar,

    /// <summary><c>&lt;</c>.</summary>
    Less,

    /// <summary><c>&gt;</c>.</summary>
    Greater,

    /// <summary><c>(</c>.</summary>
    LeftParenthesis,

    /// <summary><c>[</c>.</summary>
    LeftBracket,

    /// <summary><c>{</c>.</summary>
    LeftBrace,

    /// <summary><c>)</c> closing a <c>(</c>.</summary>
    RightParenthesis,

    /// <summary><c>]</c> closing a <c>[</c>.</summary>
    RightBracket,

    /// <summary><c>}</c> closing a <c>{</c>.</summary>
    RightBrace,

    /// <summary><c>@name</c>, a format such as <c>@base64</c> (FORMAT); the value is the name without <c>@</c>.</summary>
    Format,

    /// <summary>A number literal such as <c>1</c>, <c>.5</c> or <c>1e3</c> (LITERAL); the value is its text.</summary>
    Number,

    /// <summary>The <c>"</c> opening a string (QQSTRING_START).</summary>
    StringStart,

    /// <summary>A run of string text or of escapes (QQSTRING_TEXT); the value is the decoded text.</summary>
    StringText,

    /// <summary><c>\(</c> opening an interpolation inside a string (QQSTRING_INTERP_START).</summary>
    InterpolationStart,

    /// <summary>The <c>)</c> closing an interpolation (QQSTRING_INTERP_END).</summary>
    InterpolationEnd,

    /// <summary>The <c>"</c> closing a string (QQSTRING_END).</summary>
    StringEnd,

    /// <summary>An identifier, possibly module-qualified such as <c>a::b</c> (IDENT).</summary>
    Identifier,

    /// <summary><c>.name</c> (FIELD); the value is the name without the dot.</summary>
    Field,

    /// <summary><c>$name</c>, possibly module-qualified (BINDING); the value is the name without <c>$</c>.</summary>
    Binding,

    /// <summary>A byte no rule accepts, or a closing bracket that closes nothing open (INVALID_CHARACTER).</summary>
    InvalidCharacter,

    /// <summary>The end of the program; it carries the location of the token before it, as jq's does.</summary>
    EndOfFile,
}
