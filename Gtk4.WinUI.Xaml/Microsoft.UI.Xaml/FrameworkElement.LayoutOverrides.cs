using System;
using System.Reflection;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

public partial class FrameworkElement
{
	/// <summary>
	/// Measures the children and returns the size this element needs. A subclass (typically a <c>Panel</c>) that
	/// overrides it drives its own layout: it calls <c>Measure</c> on each child and reports the desired size, as in
	/// WinUI. The default measures nothing and returns an empty size.
	/// </summary>
	protected virtual Size MeasureOverride(Size availableSize) => default;

	/// <summary>
	/// Positions the children and returns the size actually used. A subclass that overrides it calls <c>Arrange</c> on
	/// each child; the GTK widgets are then placed at the arranged rectangles. The default returns
	/// <paramref name="finalSize"/>.
	/// </summary>
	protected virtual Size ArrangeOverride(Size finalSize) => finalSize;

	/// <summary>True when this element's class overrides <c>MeasureOverride</c> or <c>ArrangeOverride</c>.</summary>
	internal bool OverridesLayout
	{
		get
		{
			const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
				| BindingFlags.DeclaredOnly;
			for (var type = GetType(); type != null && type != typeof(FrameworkElement); type = type.BaseType)
				if (type.GetMethod(nameof(MeasureOverride), flags, null, new[] { typeof(Size) }, null) != null
					|| type.GetMethod(nameof(ArrangeOverride), flags, null, new[] { typeof(Size) }, null) != null)
					return true;
			return false;
		}
	}

	/// <summary>Routes the peer's layout passes to the overrides when the class has them.</summary>
	void HookLayoutOverrides()
	{
		if (Peer is not HostedPanel host || !OverridesLayout)
			return;
		host.Measurer = size => ToWpfSize(MeasureOverride(new Size(size.Width, size.Height)));
		host.Arranger = size => ToWpfSize(ArrangeOverride(new Size(size.Width, size.Height)));
	}

	static Wpf.Size ToWpfSize(Size size) => new Wpf.Size(size.Width, size.Height);
}
