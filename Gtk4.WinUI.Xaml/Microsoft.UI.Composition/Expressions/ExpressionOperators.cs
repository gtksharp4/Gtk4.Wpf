using System;
using System.Numerics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Composition;

/// <summary>The operators of the expression language, on the value kinds Composition has.</summary>
static class ExpressionOperators
{
	public static bool AsBool(object value, string op) =>
		value is bool b ? b : throw new InvalidOperationException("'" + op + "' needs a boolean, not " + Name(value) + ".");

	public static string Name(object? value) => value == null ? "nothing" : value.GetType().Name;

	static InvalidOperationException Unsupported(string op, object? a, object? b) =>
		new InvalidOperationException("'" + op + "' is not defined for " + Name(a) + " and " + Name(b) + ".");

	public static object Add(object a, object b)
	{
		switch (a)
		{
			case float x when b is float y: return x + y;
			case Vector2 x when b is Vector2 y: return x + y;
			case Vector3 x when b is Vector3 y: return x + y;
			case Vector4 x when b is Vector4 y: return x + y;
			case Matrix3x2 x when b is Matrix3x2 y: return x + y;
			case Matrix4x4 x when b is Matrix4x4 y: return x + y;
			default: throw Unsupported("+", a, b);
		}
	}

	public static object Subtract(object a, object b)
	{
		switch (a)
		{
			case float x when b is float y: return x - y;
			case Vector2 x when b is Vector2 y: return x - y;
			case Vector3 x when b is Vector3 y: return x - y;
			case Vector4 x when b is Vector4 y: return x - y;
			case Matrix3x2 x when b is Matrix3x2 y: return x - y;
			case Matrix4x4 x when b is Matrix4x4 y: return x - y;
			default: throw Unsupported("-", a, b);
		}
	}

	public static object Multiply(object a, object b)
	{
		switch (a)
		{
			case float x when b is float y: return x * y;
			case float x when b is Vector2 y: return x * y;
			case float x when b is Vector3 y: return x * y;
			case float x when b is Vector4 y: return x * y;
			case Vector2 x when b is float y: return x * y;
			case Vector3 x when b is float y: return x * y;
			case Vector4 x when b is float y: return x * y;
			case Vector2 x when b is Vector2 y: return x * y;
			case Vector3 x when b is Vector3 y: return x * y;
			case Vector4 x when b is Vector4 y: return x * y;
			case Matrix3x2 x when b is Matrix3x2 y: return x * y;
			case Matrix3x2 x when b is float y: return x * y;
			case Matrix4x4 x when b is Matrix4x4 y: return x * y;
			case Matrix4x4 x when b is float y: return x * y;
			default: throw Unsupported("*", a, b);
		}
	}

	public static object Divide(object a, object b)
	{
		switch (a)
		{
			case float x when b is float y: return x / y;
			case Vector2 x when b is float y: return x / y;
			case Vector3 x when b is float y: return x / y;
			case Vector4 x when b is float y: return x / y;
			case Vector2 x when b is Vector2 y: return x / y;
			case Vector3 x when b is Vector3 y: return x / y;
			case Vector4 x when b is Vector4 y: return x / y;
			default: throw Unsupported("/", a, b);
		}
	}

	public static object Modulo(object a, object b) =>
		a is float x && b is float y ? (object)(x % y) : throw Unsupported("%", a, b);

	public static object Negate(object a)
	{
		switch (a)
		{
			case float x: return -x;
			case Vector2 x: return -x;
			case Vector3 x: return -x;
			case Vector4 x: return -x;
			case Matrix3x2 x: return -x;
			case Matrix4x4 x: return -x;
			default: throw new InvalidOperationException("'-' is not defined for " + Name(a) + ".");
		}
	}

	public static object Relational(string op, object a, object b)
	{
		if (a is not float x || b is not float y)
			throw Unsupported(op, a, b);
		switch (op)
		{
			case "<": return x < y;
			case ">": return x > y;
			case "<=": return x <= y;
			default: return x >= y;
		}
	}

	public static object Equality(string op, object a, object b)
	{
		bool equal;
		if (a is float x && b is float y)
			equal = x == y;
		else if (a.GetType() == b.GetType())
			equal = a.Equals(b);
		else
			throw Unsupported(op, a, b);
		return op == "==" ? equal : !equal;
	}
}

/// <summary>Member access on expression values: the components and swizzles, and the properties of objects.</summary>
static class ExpressionMembers
{
	public static object Get(object owner, string name)
	{
		switch (owner)
		{
			case CompositionObject composition: return composition.ReadExpressionProperty(name);
			case float: break;
			case Vector2 v: return Swizzle(name, c => c switch { 'x' => v.X, 'y' => v.Y, _ => Bad(name) });
			case Vector3 v: return Swizzle(name, c => c switch { 'x' => v.X, 'y' => v.Y, 'z' => v.Z, _ => Bad(name) });
			case Vector4 v:
				return Swizzle(name, c => c switch { 'x' => v.X, 'y' => v.Y, 'z' => v.Z, 'w' => v.W, _ => Bad(name) });
			case Quaternion q:
				return Swizzle(name, c => c switch { 'x' => q.X, 'y' => q.Y, 'z' => q.Z, 'w' => q.W, _ => Bad(name) });
			case Color color:
				switch (name)
				{
					case "A": return (float)color.A;
					case "R": return (float)color.R;
					case "G": return (float)color.G;
					case "B": return (float)color.B;
				}
				break;
			case Matrix3x2 m:
				switch (name)
				{
					case "M11": return m.M11;
					case "M12": return m.M12;
					case "M21": return m.M21;
					case "M22": return m.M22;
					case "M31": return m.M31;
					case "M32": return m.M32;
				}
				break;
			case Matrix4x4 m:
				switch (name)
				{
					case "M11": return m.M11; case "M12": return m.M12; case "M13": return m.M13; case "M14": return m.M14;
					case "M21": return m.M21; case "M22": return m.M22; case "M23": return m.M23; case "M24": return m.M24;
					case "M31": return m.M31; case "M32": return m.M32; case "M33": return m.M33; case "M34": return m.M34;
					case "M41": return m.M41; case "M42": return m.M42; case "M43": return m.M43; case "M44": return m.M44;
				}
				break;
		}
		throw new InvalidOperationException(ExpressionOperators.Name(owner) + " has no member '" + name + "'.");
	}

	static float Bad(string name) => throw new InvalidOperationException("The component '" + name + "' does not exist.");

	// "X" is a scalar; "XY", "XYZ" and "XYZW" pick components in the given order (so "YX" swaps).
	static object Swizzle(string name, Func<char, float> component)
	{
		var letters = name.ToLowerInvariant();
		float Pick(int i) => component(letters[i]);
		switch (letters.Length)
		{
			case 1: return Pick(0);
			case 2: return new Vector2(Pick(0), Pick(1));
			case 3: return new Vector3(Pick(0), Pick(1), Pick(2));
			case 4: return new Vector4(Pick(0), Pick(1), Pick(2), Pick(3));
			default: throw new InvalidOperationException("'" + name + "' is not a component list.");
		}
	}
}
