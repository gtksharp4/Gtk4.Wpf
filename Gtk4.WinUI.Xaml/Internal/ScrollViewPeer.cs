using System;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The peer of a WinUI ScrollView: the engine's scroll viewer, which also reports a change of the extent (its own
/// ScrollChanged is raised for an offset change only). A change of both extent axes in one layout is reported once.
/// </summary>
sealed class ScrollViewPeer : WpfC.ScrollViewer
{
	bool _extentPending;

	public event Action? ExtentChanged;

	/// <summary>Raised at once when the extent, the viewport or a computed scroll bar visibility changed.</summary>
	public event Action? ComputedChanged;

	protected override void OnPropertyChanged(Wpf.DependencyPropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		var p = e.Property;
		if (p == ExtentWidthProperty || p == ExtentHeightProperty)
		{
			if (!_extentPending)
			{
				_extentPending = true;
				Dispatcher.BeginInvoke(new Action(() =>
				{
					_extentPending = false;
					ExtentChanged?.Invoke();
				}), Wpf.Threading.DispatcherPriority.Normal);
			}
			ComputedChanged?.Invoke();
		}
		else if (p == ViewportWidthProperty || p == ViewportHeightProperty
			|| p == ComputedHorizontalScrollBarVisibilityProperty || p == ComputedVerticalScrollBarVisibilityProperty)
			ComputedChanged?.Invoke();
	}
}
