namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>An operation on two ints, giving an int or (on overflow) a float.</summary>
/// <param name="left">The left operand.</param>
/// <param name="right">The right operand.</param>
/// <returns>The value.</returns>
internal delegate MillerValue IntOperation(long left, long right);

/// <summary>An operation on two ints that gives an int.</summary>
/// <param name="left">The left operand.</param>
/// <param name="right">The right operand.</param>
/// <returns>The int.</returns>
internal delegate long IntOnlyOperation(long left, long right);

/// <summary>An operation on two floats.</summary>
/// <param name="left">The left operand.</param>
/// <param name="right">The right operand.</param>
/// <returns>The float.</returns>
internal delegate double FloatOperation(double left, double right);

/// <summary>An operation on two values, called for the operand kinds a disposition table marks to compute.</summary>
/// <param name="left">The left operand.</param>
/// <param name="right">The right operand.</param>
/// <returns>The value.</returns>
internal delegate MillerValue BinaryOperation(MillerValue left, MillerValue right);

/// <summary>An operation on one value, called for the operand kinds a disposition table marks to compute.</summary>
/// <param name="operand">The operand.</param>
/// <returns>The value.</returns>
internal delegate MillerValue UnaryOperation(MillerValue operand);
