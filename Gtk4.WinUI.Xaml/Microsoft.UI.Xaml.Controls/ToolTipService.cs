using System;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfThreading = System.Windows.Threading;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Attaches tooltips to elements: the pointer resting on an element shows its tooltip after a short delay, and
/// leaving or pressing hides it.
/// </summary>
public static class ToolTipService
{
	static readonly ConditionalWeakTable<UIElement, Hover> _hovers = new ConditionalWeakTable<UIElement, Hover>();

	/// <summary>How long the pointer rests on an element before its tooltip shows.</summary>
	internal static TimeSpan ShowDelay { get; set; } = TimeSpan.FromMilliseconds(400);

	public static DependencyProperty ToolTipProperty { get; } = DependencyProperty.RegisterAttached(
		"ToolTip", typeof(object), typeof(ToolTipService), new PropertyMetadata(null!, OnToolTipChanged));

	public static DependencyProperty PlacementProperty { get; } = DependencyProperty.RegisterAttached(
		"Placement", typeof(PlacementMode), typeof(ToolTipService), new PropertyMetadata(PlacementMode.Top));

	public static DependencyProperty PlacementTargetProperty { get; } = DependencyProperty.RegisterAttached(
		"PlacementTarget", typeof(UIElement), typeof(ToolTipService), new PropertyMetadata(null!));

	public static object GetToolTip(DependencyObject element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		return element.GetValue(ToolTipProperty);
	}

	public static void SetToolTip(DependencyObject element, object value)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		element.SetValue(ToolTipProperty, value);
	}

	public static PlacementMode GetPlacement(DependencyObject element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		return (PlacementMode)element.GetValue(PlacementProperty);
	}

	public static void SetPlacement(DependencyObject element, PlacementMode value)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		element.SetValue(PlacementProperty, value);
	}

	public static UIElement GetPlacementTarget(DependencyObject element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		return (UIElement)element.GetValue(PlacementTargetProperty);
	}

	public static void SetPlacementTarget(DependencyObject element, UIElement value)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		element.SetValue(PlacementTargetProperty, value);
	}

	/// <summary>Shows the tooltip of <paramref name="element"/> now, as when the delay has passed (tests).</summary>
	internal static void ShowNow(UIElement element)
	{
		if (_hovers.TryGetValue(element, out var hover))
			hover.Show();
	}

	/// <summary>The tooltip shown for <paramref name="element"/>, or null while none is.</summary>
	internal static ToolTip? OpenToolTipOf(UIElement element) =>
		_hovers.TryGetValue(element, out var hover) ? hover.Open : null;

	static void OnToolTipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is not FrameworkElement element)
			return;
		if (!_hovers.TryGetValue(element, out var hover))
		{
			hover = new Hover(element);
			_hovers.Add(element, hover);
		}
		hover.Hide();
		hover.DropWrapper();
	}

	sealed class Hover
	{
		readonly FrameworkElement _element;
		WpfThreading.DispatcherTimer? _timer;
		ToolTip? _wrapper;

		public Hover(FrameworkElement element)
		{
			_element = element;
			element.Peer.MouseEnter += (s, e) =>
			{
				Pointer = ToWinUI(e.GetPosition(_element.Peer));
				Arm();
			};
			element.Peer.MouseMove += (s, e) => Pointer = ToWinUI(e.GetPosition(_element.Peer));
			element.Peer.MouseLeave += (s, e) => Hide();
			element.Peer.PreviewMouseDown += (s, e) => Hide();
		}

		public ToolTip? Open { get; private set; }

		Point Pointer { get; set; }

		static Point ToWinUI(Wpf.Point p) => new Point(p.X, p.Y);

		void Arm()
		{
			Hide();
			if (_element.GetValue(ToolTipProperty) == null)
				return;
			if (ShowDelay <= TimeSpan.Zero)
			{
				Show();
				return;
			}
			_timer = new WpfThreading.DispatcherTimer { Interval = ShowDelay };
			_timer.Tick += (s, e) => Show();
			_timer.Start();
		}

		public void Show()
		{
			_timer?.Stop();
			_timer = null;
			if (Open != null || !_element.Peer.IsVisible)
				return;
			var value = _element.GetValue(ToolTipProperty);
			if (value == null || _element.XamlRoot == null)
				return;
			var tip = value as ToolTip ?? (_wrapper ??= new ToolTip { Content = value });
			tip.Anchor = _element;
			tip.Pointer = Pointer;
			if (value is not ToolTip)
				tip.Placement = (PlacementMode)_element.GetValue(PlacementProperty);
			if (_element.GetValue(PlacementTargetProperty) is UIElement target && tip.PlacementTarget == null)
				tip.PlacementTarget = target;
			Open = tip;
			tip.IsOpen = true;
		}

		/// <summary>Releases the tooltip made around a non-ToolTip value (and the value it hosts).</summary>
		public void DropWrapper()
		{
			if (_wrapper != null)
				_wrapper.Content = null!;
			_wrapper = null;
		}

		public void Hide()
		{
			_timer?.Stop();
			_timer = null;
			var tip = Open;
			Open = null;
			if (tip != null)
				tip.IsOpen = false;
		}
	}
}
