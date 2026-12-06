using System;
using WpfMedia = System.Windows.Media;
using WpfShapes = System.Windows.Shapes;

namespace Microsoft.UI.Xaml.Media;

[Markup.ContentProperty(Name = "Figures")]
public sealed partial class PathGeometry : Geometry
{
	public PathGeometry()
	{
	}

	public static DependencyProperty FillRuleProperty { get; } = DependencyProperty.Register(
		nameof(FillRule), typeof(FillRule), typeof(PathGeometry), new PropertyMetadata(FillRule.EvenOdd));

	public FillRule FillRule
	{
		get => (FillRule)GetValue(FillRuleProperty);
		set => SetValue(FillRuleProperty, value);
	}

	public static DependencyProperty FiguresProperty { get; } = DependencyProperty.Register(
		nameof(Figures), typeof(PathFigureCollection), typeof(PathGeometry), new PropertyMetadata(null!));

	public PathFigureCollection Figures
	{
		get
		{
			var figures = (PathFigureCollection?)GetValue(FiguresProperty);
			if (figures == null)
			{
				figures = new PathFigureCollection();
				SetValue(FiguresProperty, figures);
			}
			return figures;
		}
		set => SetValue(FiguresProperty, value);
	}

	string? _data;

	/// <summary>
	/// The path mini-language text this geometry was parsed from ("M 0,0 L 10,10 Z", with an optional leading F0
	/// or F1). Setting it replaces <see cref="Figures"/> and <see cref="FillRule"/> with what the text describes.
	/// </summary>
	internal string? Data
	{
		get => _data;
		set
		{
			_data = value;
			var figures = Figures;
			figures.Clear();
			if (string.IsNullOrWhiteSpace(value))
				return;
			var parsed = WpfMedia.Geometry.Parse(value!);
			if (parsed is not WpfMedia.PathGeometry path)
				return;
			foreach (var figure in path.Figures)
				figures.Add(PathFigure.FromPeer(figure));
			FillRule = path.FillRule == WpfShapes.FillRule.Nonzero ? FillRule.Nonzero : FillRule.EvenOdd;
		}
	}

	internal override WpfMedia.Geometry CreateCore()
	{
		var geometry = new WpfMedia.PathGeometry
		{
			FillRule = FillRule == FillRule.Nonzero ? WpfShapes.FillRule.Nonzero : WpfShapes.FillRule.EvenOdd,
		};
		foreach (var figure in Figures)
			geometry.Figures.Add(figure.CreatePeer());
		return geometry;
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp == FiguresProperty)
		{
			ChangeRelay.Rehook(this, oldValue, newValue);
		}
		base.OnPropertyChangedCore(dp, oldValue, newValue);
	}
}

[Markup.ContentProperty(Name = "Children")]
public sealed class GeometryGroup : Geometry
{
	public GeometryGroup()
	{
	}

	public static DependencyProperty ChildrenProperty { get; } = DependencyProperty.Register(
		nameof(Children), typeof(GeometryCollection), typeof(GeometryGroup), new PropertyMetadata(null!));

	public static DependencyProperty FillRuleProperty { get; } = DependencyProperty.Register(
		nameof(FillRule), typeof(FillRule), typeof(GeometryGroup), new PropertyMetadata(FillRule.EvenOdd));

	public GeometryCollection Children
	{
		get
		{
			var children = (GeometryCollection?)GetValue(ChildrenProperty);
			if (children == null)
			{
				children = new GeometryCollection();
				SetValue(ChildrenProperty, children);
			}
			return children;
		}
		set => SetValue(ChildrenProperty, value);
	}

	public FillRule FillRule
	{
		get => (FillRule)GetValue(FillRuleProperty);
		set => SetValue(FillRuleProperty, value);
	}

	internal override WpfMedia.Geometry CreateCore()
	{
		var group = new WpfMedia.GeometryGroup
		{
			FillRule = FillRule == FillRule.Nonzero ? WpfShapes.FillRule.Nonzero : WpfShapes.FillRule.EvenOdd,
		};
		foreach (var child in Children)
			group.Children.Add(child.CreatePeerGeometry());
		return group;
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp == ChildrenProperty)
		{
			ChangeRelay.Rehook(this, oldValue, newValue);
		}
		base.OnPropertyChangedCore(dp, oldValue, newValue);
	}
}
