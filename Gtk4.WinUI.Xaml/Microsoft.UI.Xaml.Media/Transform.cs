using System;
using System.Collections;
using System.Collections.Generic;
using Windows.Foundation;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

/// <summary>
/// The base of the 2D transforms. Each transform keeps one WPF <see cref="WpfMedia.MatrixTransform"/> peer in step
/// with its properties, so an element that takes it as its <see cref="UIElement.RenderTransform"/> repaints when a
/// property changes.
/// </summary>
public class Transform : GeneralTransform
{
	WpfMedia.MatrixTransform? _peer;
	Action? _changed;

	internal Transform()
	{
	}

	/// <summary>The affine matrix of this transform.</summary>
	internal virtual Matrix MatrixCore => Matrix.Identity;

	/// <summary>The WPF transform that draws this one; it follows later property changes.</summary>
	internal WpfMedia.Transform Peer => _peer ??= new WpfMedia.MatrixTransform(ToWpf(MatrixCore));

	/// <summary>Raised after the matrix changed, for a group or an element that holds this transform.</summary>
	internal event Action Changed
	{
		add => _changed += value;
		remove => _changed -= value;
	}

	internal static WpfMedia.Matrix ToWpf(Matrix m) => new WpfMedia.Matrix(m.M11, m.M12, m.M21, m.M22, m.OffsetX, m.OffsetY);

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue) =>
		NotifyChanged();

	internal void NotifyChanged()
	{
		if (_peer != null)
			_peer.Matrix = ToWpf(MatrixCore);
		_changed?.Invoke();
	}

	protected override GeneralTransform InverseCore
	{
		get
		{
			var m = MatrixCore;
			return m.HasInverse ? new MatrixTransform { Matrix = m.Invert() } : null!;
		}
	}

	protected override bool TryTransformCore(Point inPoint, out Point outPoint)
	{
		outPoint = MatrixCore.Transform(inPoint);
		return true;
	}

	protected override Rect TransformBoundsCore(Rect rect) => Bounds(MatrixCore, rect);

	internal static Rect Bounds(Matrix m, Rect rect)
	{
		if (rect.IsEmpty)
			return rect;
		var corners = new[]
		{
			m.Transform(new Point(rect.Left, rect.Top)), m.Transform(new Point(rect.Right, rect.Top)),
			m.Transform(new Point(rect.Left, rect.Bottom)), m.Transform(new Point(rect.Right, rect.Bottom)),
		};
		double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
		foreach (var c in corners)
		{
			minX = Math.Min(minX, c.X);
			minY = Math.Min(minY, c.Y);
			maxX = Math.Max(maxX, c.X);
			maxY = Math.Max(maxY, c.Y);
		}
		return new Rect(minX, minY, maxX - minX, maxY - minY);
	}
}

public sealed class ScaleTransform : Transform
{
	public ScaleTransform()
	{
	}

	public static DependencyProperty CenterXProperty { get; } = DependencyProperty.Register(
		nameof(CenterX), typeof(double), typeof(ScaleTransform), new PropertyMetadata(0.0));

	public static DependencyProperty CenterYProperty { get; } = DependencyProperty.Register(
		nameof(CenterY), typeof(double), typeof(ScaleTransform), new PropertyMetadata(0.0));

	public static DependencyProperty ScaleXProperty { get; } = DependencyProperty.Register(
		nameof(ScaleX), typeof(double), typeof(ScaleTransform), new PropertyMetadata(1.0));

	public static DependencyProperty ScaleYProperty { get; } = DependencyProperty.Register(
		nameof(ScaleY), typeof(double), typeof(ScaleTransform), new PropertyMetadata(1.0));

	public double CenterX
	{
		get => (double)GetValue(CenterXProperty);
		set => SetValue(CenterXProperty, value);
	}

	public double CenterY
	{
		get => (double)GetValue(CenterYProperty);
		set => SetValue(CenterYProperty, value);
	}

	public double ScaleX
	{
		get => (double)GetValue(ScaleXProperty);
		set => SetValue(ScaleXProperty, value);
	}

	public double ScaleY
	{
		get => (double)GetValue(ScaleYProperty);
		set => SetValue(ScaleYProperty, value);
	}

	internal override Matrix MatrixCore => Matrix.Scaling(ScaleX, ScaleY, CenterX, CenterY);
}

public sealed class TranslateTransform : Transform
{
	public TranslateTransform()
	{
	}

	public static DependencyProperty XProperty { get; } = DependencyProperty.Register(
		nameof(X), typeof(double), typeof(TranslateTransform), new PropertyMetadata(0.0));

	public static DependencyProperty YProperty { get; } = DependencyProperty.Register(
		nameof(Y), typeof(double), typeof(TranslateTransform), new PropertyMetadata(0.0));

	public double X
	{
		get => (double)GetValue(XProperty);
		set => SetValue(XProperty, value);
	}

	public double Y
	{
		get => (double)GetValue(YProperty);
		set => SetValue(YProperty, value);
	}

	internal override Matrix MatrixCore => Matrix.Translation(X, Y);
}

public sealed class RotateTransform : Transform
{
	public RotateTransform()
	{
	}

	public static DependencyProperty AngleProperty { get; } = DependencyProperty.Register(
		nameof(Angle), typeof(double), typeof(RotateTransform), new PropertyMetadata(0.0));

	public static DependencyProperty CenterXProperty { get; } = DependencyProperty.Register(
		nameof(CenterX), typeof(double), typeof(RotateTransform), new PropertyMetadata(0.0));

	public static DependencyProperty CenterYProperty { get; } = DependencyProperty.Register(
		nameof(CenterY), typeof(double), typeof(RotateTransform), new PropertyMetadata(0.0));

	/// <summary>The clockwise angle in degrees.</summary>
	public double Angle
	{
		get => (double)GetValue(AngleProperty);
		set => SetValue(AngleProperty, value);
	}

	public double CenterX
	{
		get => (double)GetValue(CenterXProperty);
		set => SetValue(CenterXProperty, value);
	}

	public double CenterY
	{
		get => (double)GetValue(CenterYProperty);
		set => SetValue(CenterYProperty, value);
	}

	internal override Matrix MatrixCore => Matrix.Rotation(Angle, CenterX, CenterY);
}

public sealed class SkewTransform : Transform
{
	public SkewTransform()
	{
	}

	public static DependencyProperty AngleXProperty { get; } = DependencyProperty.Register(
		nameof(AngleX), typeof(double), typeof(SkewTransform), new PropertyMetadata(0.0));

	public static DependencyProperty AngleYProperty { get; } = DependencyProperty.Register(
		nameof(AngleY), typeof(double), typeof(SkewTransform), new PropertyMetadata(0.0));

	public static DependencyProperty CenterXProperty { get; } = DependencyProperty.Register(
		nameof(CenterX), typeof(double), typeof(SkewTransform), new PropertyMetadata(0.0));

	public static DependencyProperty CenterYProperty { get; } = DependencyProperty.Register(
		nameof(CenterY), typeof(double), typeof(SkewTransform), new PropertyMetadata(0.0));

	public double AngleX
	{
		get => (double)GetValue(AngleXProperty);
		set => SetValue(AngleXProperty, value);
	}

	public double AngleY
	{
		get => (double)GetValue(AngleYProperty);
		set => SetValue(AngleYProperty, value);
	}

	public double CenterX
	{
		get => (double)GetValue(CenterXProperty);
		set => SetValue(CenterXProperty, value);
	}

	public double CenterY
	{
		get => (double)GetValue(CenterYProperty);
		set => SetValue(CenterYProperty, value);
	}

	internal override Matrix MatrixCore => Matrix.Skewing(AngleX, AngleY, CenterX, CenterY);
}

public sealed class MatrixTransform : Transform
{
	public MatrixTransform()
	{
	}

	public static DependencyProperty MatrixProperty { get; } = DependencyProperty.Register(
		nameof(Matrix), typeof(Matrix), typeof(MatrixTransform), new PropertyMetadata(Matrix.Identity));

	public Matrix Matrix
	{
		get => (Matrix)GetValue(MatrixProperty);
		set => SetValue(MatrixProperty, value);
	}

	internal override Matrix MatrixCore => Matrix;
}

/// <summary>Scale, then skew, then rotate, then translate; the center applies to the first three.</summary>
public sealed class CompositeTransform : Transform
{
	public CompositeTransform()
	{
	}

	public static DependencyProperty CenterXProperty { get; } = Register(nameof(CenterX), 0.0);

	public static DependencyProperty CenterYProperty { get; } = Register(nameof(CenterY), 0.0);

	public static DependencyProperty RotationProperty { get; } = Register(nameof(Rotation), 0.0);

	public static DependencyProperty ScaleXProperty { get; } = Register(nameof(ScaleX), 1.0);

	public static DependencyProperty ScaleYProperty { get; } = Register(nameof(ScaleY), 1.0);

	public static DependencyProperty SkewXProperty { get; } = Register(nameof(SkewX), 0.0);

	public static DependencyProperty SkewYProperty { get; } = Register(nameof(SkewY), 0.0);

	public static DependencyProperty TranslateXProperty { get; } = Register(nameof(TranslateX), 0.0);

	public static DependencyProperty TranslateYProperty { get; } = Register(nameof(TranslateY), 0.0);

	static DependencyProperty Register(string name, double value) => DependencyProperty.Register(
		name, typeof(double), typeof(CompositeTransform), new PropertyMetadata(value));

	public double CenterX
	{
		get => (double)GetValue(CenterXProperty);
		set => SetValue(CenterXProperty, value);
	}

	public double CenterY
	{
		get => (double)GetValue(CenterYProperty);
		set => SetValue(CenterYProperty, value);
	}

	public double Rotation
	{
		get => (double)GetValue(RotationProperty);
		set => SetValue(RotationProperty, value);
	}

	public double ScaleX
	{
		get => (double)GetValue(ScaleXProperty);
		set => SetValue(ScaleXProperty, value);
	}

	public double ScaleY
	{
		get => (double)GetValue(ScaleYProperty);
		set => SetValue(ScaleYProperty, value);
	}

	public double SkewX
	{
		get => (double)GetValue(SkewXProperty);
		set => SetValue(SkewXProperty, value);
	}

	public double SkewY
	{
		get => (double)GetValue(SkewYProperty);
		set => SetValue(SkewYProperty, value);
	}

	public double TranslateX
	{
		get => (double)GetValue(TranslateXProperty);
		set => SetValue(TranslateXProperty, value);
	}

	public double TranslateY
	{
		get => (double)GetValue(TranslateYProperty);
		set => SetValue(TranslateYProperty, value);
	}

	internal override Matrix MatrixCore
	{
		get
		{
			var m = Matrix.Scaling(ScaleX, ScaleY, CenterX, CenterY);
			m = Matrix.Multiply(m, Matrix.Skewing(SkewX, SkewY, CenterX, CenterY));
			m = Matrix.Multiply(m, Matrix.Rotation(Rotation, CenterX, CenterY));
			return Matrix.Multiply(m, Matrix.Translation(TranslateX, TranslateY));
		}
	}
}

/// <summary>The ordered transforms of a <see cref="TransformGroup"/>; the group follows every change.</summary>
public sealed class TransformCollection : IList<Transform>
{
	readonly List<Transform> _items = new List<Transform>();

	public TransformCollection()
	{
	}

	/// <summary>Raised after the list or one of its transforms changed.</summary>
	internal Action? Changed { get; set; }

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public Transform this[int index]
	{
		get => _items[index];
		set
		{
			if (value == null) throw new ArgumentNullException(nameof(value));
			_items[index].Changed -= Notify;
			_items[index] = value;
			value.Changed += Notify;
			Notify();
		}
	}

	public void Add(Transform item) => Insert(_items.Count, item);

	public void Insert(int index, Transform item)
	{
		if (item == null) throw new ArgumentNullException(nameof(item));
		_items.Insert(index, item);
		item.Changed += Notify;
		Notify();
	}

	public void RemoveAt(int index)
	{
		_items[index].Changed -= Notify;
		_items.RemoveAt(index);
		Notify();
	}

	public bool Remove(Transform item)
	{
		int index = _items.IndexOf(item);
		if (index < 0)
			return false;
		RemoveAt(index);
		return true;
	}

	public void Clear()
	{
		foreach (var item in _items)
			item.Changed -= Notify;
		_items.Clear();
		Notify();
	}

	public int IndexOf(Transform item) => _items.IndexOf(item);

	public bool Contains(Transform item) => _items.Contains(item);

	public void CopyTo(Transform[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<Transform> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	void Notify() => Changed?.Invoke();
}

[Markup.ContentProperty(Name = "Children")]
public sealed class TransformGroup : Transform
{
	public TransformGroup()
	{
	}

	public static DependencyProperty ChildrenProperty { get; } = DependencyProperty.Register(
		nameof(Children), typeof(TransformCollection), typeof(TransformGroup), new PropertyMetadata(null!));

	/// <summary>The transforms, applied in order; created on first use.</summary>
	public TransformCollection Children
	{
		get
		{
			var children = (TransformCollection?)GetValue(ChildrenProperty);
			if (children == null)
			{
				children = new TransformCollection();
				SetValue(ChildrenProperty, children);
			}
			return children;
		}
		set => SetValue(ChildrenProperty, value);
	}

	/// <summary>The combined matrix of the children.</summary>
	public Matrix Value => MatrixCore;

	internal override Matrix MatrixCore
	{
		get
		{
			var m = Matrix.Identity;
			if (GetValue(ChildrenProperty) is TransformCollection children)
				foreach (var child in children)
					m = Matrix.Multiply(m, child.MatrixCore);
			return m;
		}
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp == ChildrenProperty)
		{
			if (oldValue is TransformCollection old)
				old.Changed = null;
			if (newValue is TransformCollection added)
				added.Changed = NotifyChanged;
		}
		base.OnPropertyChangedCore(dp, oldValue, newValue);
	}
}
