using System;
using System.Globalization;
using Windows.Foundation;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The thumb tooltip. While the user moves the thumb (pointer or keys) and <see cref="IsThumbToolTipEnabled"/> is
/// true, a <see cref="ToolTip"/> above a horizontal slider, left of a vertical one, shows the value the thumb
/// snapped to, converted by <see cref="ThumbToolTipValueConverter"/> when one is set. It closes when the pointer is
/// released, when the pointer capture is lost, or one second after the last change when no pointer button is down.
/// A value set from code never shows it. Deviation: the tip points at the thumb's position computed from the value,
/// not at the template's thumb element.
/// </summary>
public partial class Slider
{
	static readonly TimeSpan ThumbToolTipIdle = TimeSpan.FromSeconds(1);
	ToolTip? _thumbTip;
	Wpf.Threading.DispatcherTimer? _thumbTipTimer;
	bool _pointerIsDown;

	void InitThumbToolTip()
	{
		var down = new PointerEventHandler((s, e) => _pointerIsDown = true);
		var up = new PointerEventHandler((s, e) =>
		{
			_pointerIsDown = false;
			CloseThumbToolTip();
		});
		AddHandler(PointerPressedEvent, down, true);
		AddHandler(PointerReleasedEvent, up, true);
		AddHandler(PointerCaptureLostEvent, up, true);
		AddHandler(PointerCanceledEvent, up, true);
		Unloaded += (s, e) => CloseThumbToolTip();
	}

	/// <summary>The tooltip content of <paramref name="value"/>: the converter's result, else the number.</summary>
	internal object ThumbToolTipContent(double value)
	{
		var converter = ThumbToolTipValueConverter;
		if (converter != null)
			return converter.Convert(value, typeof(object), null!, Language);
		return Math.Round(value, StepDecimals(), MidpointRounding.AwayFromZero)
			.ToString("G", CultureInfo.CurrentCulture);
	}

	int StepDecimals()
	{
		var text = Math.Abs(StepFrequency).ToString("R", CultureInfo.InvariantCulture);
		if (text.Contains("E"))
			return 15;
		int dot = text.IndexOf('.');
		return dot < 0 ? 0 : Math.Min(15, text.Length - dot - 1);
	}

	internal ToolTip? ThumbToolTip => _thumbTip;

	void ShowThumbToolTip(double value)
	{
		if (!IsThumbToolTipEnabled || XamlRoot == null)
			return;
		bool vertical = Orientation == Orientation.Vertical;
		double range = Maximum - Minimum;
		double fraction = range > 0 ? (value - Minimum) / range : 0;
		if (vertical != IsDirectionReversed)
			fraction = 1 - fraction;
		double width = ActualWidth, height = ActualHeight;
		var area = vertical
			? new Rect(0, Math.Max(0, Math.Min(height, fraction * height)), width, 0)
			: new Rect(Math.Max(0, Math.Min(width, fraction * width)), 0, 0, height);
		var tip = _thumbTip ??= new ToolTip { PlacementTarget = this };
		tip.Content = ThumbToolTipContent(value);
		tip.Placement = vertical ? PlacementMode.Left : PlacementMode.Top;
		tip.PlacementRect = area;
		if (tip.IsOpen)
			tip.IsOpen = false;
		tip.IsOpen = true;
		if (_pointerIsDown)
		{
			_thumbTipTimer?.Stop();
			return;
		}
		if (_thumbTipTimer == null)
		{
			_thumbTipTimer = new Wpf.Threading.DispatcherTimer { Interval = ThumbToolTipIdle };
			_thumbTipTimer.Tick += (s, e) => CloseThumbToolTip();
		}
		_thumbTipTimer.Stop();
		_thumbTipTimer.Start();
	}

	void CloseThumbToolTip()
	{
		_thumbTipTimer?.Stop();
		if (_thumbTip is { IsOpen: true } tip)
			tip.IsOpen = false;
	}
}
