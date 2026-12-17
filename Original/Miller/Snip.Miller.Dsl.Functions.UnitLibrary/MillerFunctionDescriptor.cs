namespace Snip.Miller.Dsl.Functions;

/// <summary>One row of Miller's function name table: a built-in function's name, class and arity.</summary>
/// <param name="Name">The name as <c>mlr help list-functions</c> lists it.</param>
/// <param name="Class">The class <c>mlr help list-functions-in-class</c> puts it in.</param>
/// <param name="Arity">The argument counts it takes.</param>
public sealed record MillerFunctionDescriptor(string Name, MillerFunctionClass Class, MillerFunctionArity Arity);
