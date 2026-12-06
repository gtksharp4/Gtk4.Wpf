using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfS = System.Windows.Shapes;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The tick marks of a slider template: one 1 px line, drawn with <see cref="Fill"/>, at every
/// <see cref="Slider.TickFrequency"/> from the slider's Minimum to its Maximum, across the bar for a horizontal
/// slider and along it for a vertical one (whose minimum is at the bottom). The slider is the control whose
/// template holds the bar (or the nearest slider above it). The layer's Slider is a native widget that does not host a
/// template, so a bar finds one only once it is loaded under it or through <c>Bind</c>; without a slider, or with a
/// TickFrequency of 0 or less, nothing is drawn. A slider that is reversed
/// has its ticks mirrored.
/// </summary>
public sealed class TickBar : FrameworkElement
{
	readonly List<(DependencyProperty Property, long Token)> _tokens = new List<(DependencyProperty, long)>();
	Slider? _slider;

	public TickBar()
	{
		Loaded += (s, e) => Attach();
		Unloaded += (s, e) => Detach();
		SizeChanged += (s, e) => Redraw();
	}

	public static DependencyProperty FillProperty { get; } = DependencyProperty.Register(
		nameof(Fill), typeof(Brush), typeof(TickBar), new PropertyMetadata(null!));

	public Brush Fill
	{
		get => (Brush)GetValue(FillProperty);
		set => SetValue(FillProperty, value);
	}

	/// <summary>The positions (along the bar, from its start) of the ticks of the last draw.</summary>
	internal IReadOnlyList<double> TickPositions => _positions;

	readonly List<double> _positions = new List<double>();

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.Canvas();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == FillProperty)
			Redraw();
	}

	void Attach()
	{
		var slider = TemplatedParentCore as Slider ?? _slider;
		for (DependencyObject? p = this; slider == null && p is FrameworkElement fe; p = fe.ParentCore)
			slider = fe.ParentCore as Slider;
		if (slider != null)
			Bind(slider);
	}

	/// <summary>Follows <paramref name="slider"/> (null to follow none).</summary>
	internal void Bind(Slider? slider)
	{
		Detach();
		_slider = slider;
		if (_slider != null)
			foreach (var dp in new[]
			{
				RangeBase.MinimumProperty, RangeBase.MaximumProperty, Slider.TickFrequencyProperty,
				Slider.OrientationProperty, Slider.IsDirectionReversedProperty,
			})
				_tokens.Add((dp, _slider.RegisterPropertyChangedCallback(dp, (o, p) => Redraw())));
		Redraw();
	}

	void Detach()
	{
		if (_slider != null)
			foreach (var (property, token) in _tokens)
				_slider.UnregisterPropertyChangedCallback(property, token);
		_tokens.Clear();
		_slider = null;
	}

	void Redraw()
	{
		var canvas = (WpfC.Canvas)Peer;
		canvas.Children.Clear();
		_positions.Clear();
		var slider = _slider;
		double width = ActualWidth, height = ActualHeight;
		if (slider == null || width <= 0 || height <= 0 || !(slider.TickFrequency > 0))
			return;
		double min = slider.Minimum, max = slider.Maximum;
		if (!(max > min))
			return;
		bool horizontal = slider.Orientation == Orientation.Horizontal;
		double length = horizontal ? width : height;
		var brush = Fill.ToWpf();
		int count = (int)Math.Floor((max - min) / slider.TickFrequency + 1e-9) + 1;
		for (int i = 0; i < count; i++)
		{
			double fraction = Math.Min(1, i * slider.TickFrequency / (max - min));
			if (!horizontal)
				fraction = 1 - fraction; // a vertical slider has its minimum at the bottom
			if (slider.IsDirectionReversed)
				fraction = 1 - fraction;
			double position = fraction * Math.Max(0, length - 1);
			_positions.Add(position);
			var tick = new WpfS.Rectangle
			{
				Width = horizontal ? 1 : width, Height = horizontal ? height : 1, Fill = brush,
			};
			WpfC.Canvas.SetLeft(tick, horizontal ? position : 0);
			WpfC.Canvas.SetTop(tick, horizontal ? 0 : position);
			canvas.Children.Add(tick);
		}
	}
}
