using System;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The peer of a WinUI ScrollView: the engine's scroll viewer, which also reports a change of the extent (its own
/// ScrollChanged is raised for an offset change only).
/// </summary>
sealed class ScrollViewPeer : WpfC.ScrollViewer
{
	public event Action? ExtentChanged;

	protected override void OnPropertyChanged(Wpf.DependencyPropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (e.Property == ExtentWidthProperty || e.Property == ExtentHeightProperty)
			ExtentChanged?.Invoke();
	}
}
