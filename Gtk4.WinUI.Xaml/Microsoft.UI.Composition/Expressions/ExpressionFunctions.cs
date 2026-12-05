using System;
using System.Collections.Generic;
using System.Numerics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Composition;

/// <summary>
/// The functions of the expression language: scalar maths (<c>Abs</c>, <c>Clamp</c>, <c>Lerp</c>, <c>Min</c>,
/// <c>Max</c>, <c>Sin</c>, <c>Cos</c>, <c>Tan</c>, <c>Asin</c>, <c>Acos</c>, <c>Atan</c>, <c>Sqrt</c>, <c>Square</c>,
/// <c>Pow</c>, <c>Mod</c>, <c>Ln</c>, <c>Log10</c>, <c>Round</c>, <c>Floor</c>, <c>Ceiling</c>, <c>ToDegrees</c>,
/// <c>ToRadians</c>), vector maths (<c>Length</c>, <c>LengthSquared</c>, <c>Distance</c>, <c>DistanceSquared</c>,
/// <c>Dot</c>, <c>Cross</c>, <c>Normalize</c>), constructors (<c>Vector2</c>, <c>Vector3</c>, <c>Vector4</c>,
/// <c>ColorRgb</c>), <c>ColorLerp</c>, and matrices and quaternions (<c>Matrix3x2.Create*</c>,
/// <c>Matrix4x4.Create*</c>, <c>Quaternion.CreateFromAxisAngle</c>, <c>Quaternion.Slerp</c>,
/// <c>Quaternion.Concatenate</c>, <c>Quaternion.Inverse</c>, <c>Inverse</c>, <c>Transform</c>). Scalars are floats. Names are case-insensitive; the constructors,
/// <c>Scale</c>, <c>Slerp</c> and the colour functions are in ExpressionFunctions.More.cs.
/// </summary>
static partial class ExpressionFunctions
{
	sealed class Function
	{
		public int Min;
		public int Max;
		public Func<object[], object> Body = null!;
	}

	static readonly Dictionary<string, Function> _functions = Build();

	public static bool Exists(string name) => _functions.ContainsKey(name);

	/// <summary>The body of the function for an argument count; a wrong count is an invalid expression.</summary>
	public static Func<object[], object> Resolve(string name, int argumentCount)
	{
		var function = _functions[name];
		if (argumentCount < function.Min || argumentCount > function.Max)
			throw new ArgumentException("The function '" + name + "' does not take " + argumentCount + " arguments.");
		return function.Body;
	}

	static void Add(Dictionary<string, Function> table, string name, int min, int max, Func<object[], object> body) =>
		table[name] = new Function { Min = min, Max = max, Body = body };

	static float F(object[] a, int i, string name) => a[i] is float f ? f
		: throw new InvalidOperationException(name + " needs a scalar for argument " + (i + 1) + ", not "
			+ ExpressionOperators.Name(a[i]) + ".");

	static Dictionary<string, Function> Build()
	{
		var t = new Dictionary<string, Function>(StringComparer.OrdinalIgnoreCase);
		void Scalar(string name, Func<float, float> f) => Add(t, name, 1, 1, a => f(F(a, 0, name)));
		Scalar("Acos", x => (float)Math.Acos(x));
		Scalar("Asin", x => (float)Math.Asin(x));
		Scalar("Atan", x => (float)Math.Atan(x));
		Scalar("Ceiling", x => (float)Math.Ceiling(x));
		Scalar("Ceil", x => (float)Math.Ceiling(x));
		Scalar("Cos", x => (float)Math.Cos(x));
		Scalar("Floor", x => (float)Math.Floor(x));
		Scalar("Ln", x => (float)Math.Log(x));
		Scalar("Log10", x => (float)Math.Log10(x));
		Scalar("Round", x => (float)Math.Round(x, MidpointRounding.AwayFromZero));
		Scalar("Sin", x => (float)Math.Sin(x));
		Scalar("Sqrt", x => (float)Math.Sqrt(x));
		Scalar("Square", x => x * x);
		Scalar("Tan", x => (float)Math.Tan(x));
		Scalar("ToDegrees", x => x * 180f / (float)Math.PI);
		Scalar("ToRadians", x => x * (float)Math.PI / 180f);
		Add(t, "Pow", 2, 2, a => (float)Math.Pow(F(a, 0, "Pow"), F(a, 1, "Pow")));
		Add(t, "Mod", 2, 2, a => F(a, 0, "Mod") % F(a, 1, "Mod"));

		Add(t, "Abs", 1, 1, a => a[0] switch
		{
			float x => Math.Abs(x),
			Vector2 v => Vector2.Abs(v),
			Vector3 v => Vector3.Abs(v),
			Vector4 v => Vector4.Abs(v),
			_ => throw new InvalidOperationException("Abs is not defined for " + ExpressionOperators.Name(a[0]) + "."),
		});
		Add(t, "Min", 2, 2, a => MinMax(a, false));
		Add(t, "Max", 2, 2, a => MinMax(a, true));
		Add(t, "Clamp", 3, 3, a => MinMax(new[] { MinMax(new[] { a[0], a[2] }, false), a[1] }, true));
		Add(t, "Lerp", 3, 3, a => Lerp(a[0], a[1], F(a, 2, "Lerp")));
		Add(t, "ColorLerp", 3, 3, a => a[0] is Color && a[1] is Color
			? VectorMath.Lerp(a[0], a[1], F(a, 2, "ColorLerp"))
			: throw new InvalidOperationException("ColorLerp needs two colours."));
		Add(t, "ColorRgb", 4, 4, a => Color.FromArgb(Byte(F(a, 0, "ColorRgb")), Byte(F(a, 1, "ColorRgb")),
			Byte(F(a, 2, "ColorRgb")), Byte(F(a, 3, "ColorRgb"))));

		Add(t, "Vector2", 2, 2, a => new Vector2(F(a, 0, "Vector2"), F(a, 1, "Vector2")));
		Add(t, "Vector3", 3, 3, a => new Vector3(F(a, 0, "Vector3"), F(a, 1, "Vector3"), F(a, 2, "Vector3")));
		Add(t, "Vector4", 4, 4, a => new Vector4(F(a, 0, "Vector4"), F(a, 1, "Vector4"), F(a, 2, "Vector4"),
			F(a, 3, "Vector4")));

		Add(t, "Length", 1, 1, a => a[0] switch
		{
			Vector2 v => v.Length(),
			Vector3 v => v.Length(),
			Vector4 v => v.Length(),
			Quaternion q => q.Length(),
			_ => throw new InvalidOperationException("Length needs a vector."),
		});
		Add(t, "LengthSquared", 1, 1, a => a[0] switch
		{
			Vector2 v => v.LengthSquared(),
			Vector3 v => v.LengthSquared(),
			Vector4 v => v.LengthSquared(),
			Quaternion q => q.LengthSquared(),
			_ => throw new InvalidOperationException("LengthSquared needs a vector."),
		});
		Add(t, "Distance", 2, 2, a => (a[0], a[1]) switch
		{
			(Vector2 x, Vector2 y) => Vector2.Distance(x, y),
			(Vector3 x, Vector3 y) => Vector3.Distance(x, y),
			(Vector4 x, Vector4 y) => Vector4.Distance(x, y),
			_ => throw new InvalidOperationException("Distance needs two vectors of one kind."),
		});
		Add(t, "DistanceSquared", 2, 2, a => (a[0], a[1]) switch
		{
			(Vector2 x, Vector2 y) => Vector2.DistanceSquared(x, y),
			(Vector3 x, Vector3 y) => Vector3.DistanceSquared(x, y),
			(Vector4 x, Vector4 y) => Vector4.DistanceSquared(x, y),
			_ => throw new InvalidOperationException("DistanceSquared needs two vectors of one kind."),
		});
		Add(t, "Dot", 2, 2, a => (a[0], a[1]) switch
		{
			(Vector2 x, Vector2 y) => Vector2.Dot(x, y),
			(Vector3 x, Vector3 y) => Vector3.Dot(x, y),
			(Vector4 x, Vector4 y) => Vector4.Dot(x, y),
			_ => throw new InvalidOperationException("Dot needs two vectors of one kind."),
		});
		Add(t, "Cross", 2, 2, a => a[0] is Vector3 x && a[1] is Vector3 y ? Vector3.Cross(x, y)
			: throw new InvalidOperationException("Cross needs two Vector3 values."));
		Add(t, "Normalize", 1, 1, a => a[0] switch
		{
			Vector2 v => Vector2.Normalize(v),
			Vector3 v => Vector3.Normalize(v),
			Vector4 v => Vector4.Normalize(v),
			Quaternion q => Quaternion.Normalize(q),
			_ => throw new InvalidOperationException("Normalize needs a vector."),
		});

		Add(t, "Matrix3x2.CreateTranslation", 1, 1, a => Matrix3x2.CreateTranslation(V2(a, 0, "CreateTranslation")));
		Add(t, "Matrix3x2.CreateFromTranslation", 1, 1,
			a => Matrix3x2.CreateTranslation(V2(a, 0, "CreateFromTranslation")));
		Add(t, "Matrix3x2.CreateScale", 1, 1, a => a[0] is float s ? Matrix3x2.CreateScale(s)
			: Matrix3x2.CreateScale(V2(a, 0, "CreateScale")));
		Add(t, "Matrix3x2.CreateFromScale", 1, 1, a => Matrix3x2.CreateScale(V2(a, 0, "CreateFromScale")));
		Add(t, "Matrix3x2.CreateRotation", 1, 2, a => a.Length == 1 ? Matrix3x2.CreateRotation(F(a, 0, "CreateRotation"))
			: Matrix3x2.CreateRotation(F(a, 0, "CreateRotation"), V2(a, 1, "CreateRotation")));
		Add(t, "Matrix3x2.CreateFromRotation", 1, 1, a => Matrix3x2.CreateRotation(F(a, 0, "CreateFromRotation")));
		Add(t, "Matrix4x4.CreateTranslation", 1, 1, a => Matrix4x4.CreateTranslation(V3(a, 0, "CreateTranslation")));
		Add(t, "Matrix4x4.CreateFromTranslation", 1, 1,
			a => Matrix4x4.CreateTranslation(V3(a, 0, "CreateFromTranslation")));
		Add(t, "Matrix4x4.CreateScale", 1, 1, a => a[0] is float s ? Matrix4x4.CreateScale(s)
			: Matrix4x4.CreateScale(V3(a, 0, "CreateScale")));
		Add(t, "Matrix4x4.CreateFromScale", 1, 1, a => Matrix4x4.CreateScale(V3(a, 0, "CreateFromScale")));
		Add(t, "Matrix4x4.CreateFromAxisAngle", 2, 2,
			a => Matrix4x4.CreateFromAxisAngle(V3(a, 0, "CreateFromAxisAngle"), F(a, 1, "CreateFromAxisAngle")));
		Add(t, "Matrix4x4.CreateRotationX", 1, 1, a => Matrix4x4.CreateRotationX(F(a, 0, "CreateRotationX")));
		Add(t, "Matrix4x4.CreateRotationY", 1, 1, a => Matrix4x4.CreateRotationY(F(a, 0, "CreateRotationY")));
		Add(t, "Matrix4x4.CreateRotationZ", 1, 1, a => Matrix4x4.CreateRotationZ(F(a, 0, "CreateRotationZ")));
		Add(t, "Matrix4x4.CreateFromQuaternion", 1, 1, a => a[0] is Quaternion q ? Matrix4x4.CreateFromQuaternion(q)
			: throw new InvalidOperationException("CreateFromQuaternion needs a quaternion."));
		Add(t, "Quaternion.CreateFromAxisAngle", 2, 2,
			a => Quaternion.CreateFromAxisAngle(V3(a, 0, "CreateFromAxisAngle"), F(a, 1, "CreateFromAxisAngle")));
		Add(t, "Quaternion.Slerp", 3, 3, a => a[0] is Quaternion x && a[1] is Quaternion y
			? Quaternion.Slerp(x, y, F(a, 2, "Slerp")) : throw new InvalidOperationException("Slerp needs two quaternions."));
		Add(t, "Quaternion.Concatenate", 2, 2, a => a[0] is Quaternion x && a[1] is Quaternion y
			? Quaternion.Concatenate(x, y) : throw new InvalidOperationException("Concatenate needs two quaternions."));
		Add(t, "Quaternion.Inverse", 1, 1, a => a[0] is Quaternion q ? Quaternion.Inverse(q)
			: throw new InvalidOperationException("Inverse needs a quaternion."));
		Add(t, "Inverse", 1, 1, a =>
		{
			switch (a[0])
			{
				case Matrix3x2 m:
					return Matrix3x2.Invert(m, out var r3) ? r3 : throw new InvalidOperationException("Not invertible.");
				case Matrix4x4 m:
					return Matrix4x4.Invert(m, out var r4) ? r4 : throw new InvalidOperationException("Not invertible.");
				case Quaternion q:
					return Quaternion.Inverse(q);
				default:
					throw new InvalidOperationException("Inverse needs a matrix or a quaternion.");
			}
		});
		Add(t, "Concatenate", 2, 2, a => (a[0], a[1]) switch
		{
			(Matrix3x2 x, Matrix3x2 y) => x * y,
			(Matrix4x4 x, Matrix4x4 y) => x * y,
			(Quaternion x, Quaternion y) => Quaternion.Concatenate(x, y),
			_ => throw new InvalidOperationException("Concatenate needs two matrices or two quaternions."),
		});
		Add(t, "Transform", 2, 2, a => (a[0], a[1]) switch
		{
			(Vector2 v, Matrix3x2 m) => Vector2.Transform(v, m),
			(Vector2 v, Matrix4x4 m) => Vector2.Transform(v, m),
			(Vector3 v, Matrix4x4 m) => Vector3.Transform(v, m),
			(Vector3 v, Quaternion q) => Vector3.Transform(v, q),
			(Vector4 v, Matrix4x4 m) => Vector4.Transform(v, m),
			_ => throw new InvalidOperationException("Transform needs a vector and a matrix or quaternion."),
		});
		AddMore(t);
		return t;
	}

	static Vector2 V2(object[] a, int i, string name) => a[i] is Vector2 v ? v
		: throw new InvalidOperationException(name + " needs a Vector2 for argument " + (i + 1) + ".");

	static Vector3 V3(object[] a, int i, string name) => a[i] is Vector3 v ? v
		: throw new InvalidOperationException(name + " needs a Vector3 for argument " + (i + 1) + ".");

	static byte Byte(float value) => (byte)Math.Max(0, Math.Min(255, Math.Round(value)));

	static object MinMax(object[] a, bool max)
	{
		switch (a[0])
		{
			case float x when a[1] is float y: return max ? Math.Max(x, y) : Math.Min(x, y);
			case Vector2 x when a[1] is Vector2 y: return max ? Vector2.Max(x, y) : Vector2.Min(x, y);
			case Vector3 x when a[1] is Vector3 y: return max ? Vector3.Max(x, y) : Vector3.Min(x, y);
			case Vector4 x when a[1] is Vector4 y: return max ? Vector4.Max(x, y) : Vector4.Min(x, y);
			default:
				throw new InvalidOperationException((max ? "Max" : "Min") + " needs two values of one kind, not "
					+ ExpressionOperators.Name(a[0]) + " and " + ExpressionOperators.Name(a[1]) + ".");
		}
	}

	static object Lerp(object from, object to, float t)
	{
		switch (from)
		{
			case float x when to is float y: return x + (y - x) * t;
			case Vector2 x when to is Vector2 y: return Vector2.Lerp(x, y, t);
			case Vector3 x when to is Vector3 y: return Vector3.Lerp(x, y, t);
			case Vector4 x when to is Vector4 y: return Vector4.Lerp(x, y, t);
			default: throw new InvalidOperationException("Lerp needs two scalars or two vectors of one kind.");
		}
	}
}
