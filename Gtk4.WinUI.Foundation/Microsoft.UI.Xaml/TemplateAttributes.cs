using System;

namespace Microsoft.UI.Xaml
{
	/// <summary>Documents a named part a control template of the class is expected to contain (design time).</summary>
	[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
	public sealed class TemplatePartAttribute : Attribute
	{
		public string Name = "";

		public Type Type = null!;

		public TemplatePartAttribute()
		{
		}
	}

	/// <summary>Documents a visual state a control template of the class is expected to define (design time).</summary>
	[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
	public sealed class TemplateVisualStateAttribute : Attribute
	{
		public string Name = "";

		public string GroupName = "";

		public TemplateVisualStateAttribute()
		{
		}
	}

	/// <summary>Documents the type of a property that holds a <see cref="Style"/> (design time).</summary>
	[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
	public sealed class StyleTypedPropertyAttribute : Attribute
	{
		public string Property = "";

		public Type StyleTargetType = null!;

		public StyleTypedPropertyAttribute()
		{
		}
	}

	/// <summary>
	/// The key of an implicit data template for <see cref="DataType"/>. Two keys are equal when their data types are,
	/// so a key made at lookup time finds the template stored under another key of the same type.
	/// </summary>
	public class DataTemplateKey
	{
		public DataTemplateKey()
		{
		}

		public DataTemplateKey(object dataType)
		{
			DataType = dataType;
		}

		public object? DataType { get; set; }

		public override bool Equals(object? obj) => obj is DataTemplateKey other && Equals(DataType, other.DataType);

		public override int GetHashCode() => DataType?.GetHashCode() ?? 0;
	}

	/// <summary>
	/// A layout that never settles. Declared so code that catches it compiles; the layer's layout engine has no cycle
	/// detection, so the layer never throws it.
	/// </summary>
	public class LayoutCycleException : Exception
	{
		public LayoutCycleException()
		{
		}

		public LayoutCycleException(string message) : base(message)
		{
		}

		public LayoutCycleException(string message, Exception innerException) : base(message, innerException)
		{
		}
	}
}

namespace Microsoft.UI.Xaml.Data
{
	/// <summary>Marks a class whose public properties may be the source of a binding (the compiled-binding metadata).</summary>
	[AttributeUsage(AttributeTargets.Class)]
	public sealed class BindableAttribute : Attribute
	{
		public BindableAttribute()
		{
		}
	}

	/// <summary>A contiguous range of item indexes, as an incremental or virtualized source reports its realized items.</summary>
	public class ItemIndexRange
	{
		public ItemIndexRange(int firstIndex, uint length)
		{
			FirstIndex = firstIndex;
			Length = length;
		}

		public int FirstIndex { get; }

		public uint Length { get; }

		/// <summary>The index of the last item of the range: <c>FirstIndex + Length - 1</c>.</summary>
		public int LastIndex => FirstIndex + (int)Length - 1;
	}
}
