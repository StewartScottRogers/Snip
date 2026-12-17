namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// The function classes <c>mlr help list-function-classes</c> lists, in that order. Each has its own
/// folder and registrar in this library.
/// </summary>
public enum MillerFunctionClass
{
    /// <summary>Miller's <c>arithmetic</c> class: operators such as <c>+</c> and <c>.+</c>, and <c>pow</c>.</summary>
    Arithmetic,

    /// <summary>Miller's <c>boolean</c> class: comparison and logical operators.</summary>
    Boolean,

    /// <summary>Miller's <c>collections</c> class: map and array functions.</summary>
    Collections,

    /// <summary>Miller's <c>conversion</c> class: type conversion, formatting and splitting.</summary>
    Conversion,

    /// <summary>Miller's <c>hashing</c> class: md5, sha1, sha256 and sha512.</summary>
    Hashing,

    /// <summary>Miller's <c>higher-order-functions</c> class: functions that take a function literal.</summary>
    HigherOrder,

    /// <summary>Miller's <c>math</c> class.</summary>
    Math,

    /// <summary>Miller's <c>stats</c> class.</summary>
    Stats,

    /// <summary>Miller's <c>string</c> class.</summary>
    String,

    /// <summary>Miller's <c>system</c> class: exec, hostname, os, stat, system, version and the dot operator.</summary>
    System,

    /// <summary>Miller's <c>time</c> class.</summary>
    Time,

    /// <summary>Miller's <c>typing</c> class: is_... and asserting_... functions and typeof.</summary>
    Typing,
}
