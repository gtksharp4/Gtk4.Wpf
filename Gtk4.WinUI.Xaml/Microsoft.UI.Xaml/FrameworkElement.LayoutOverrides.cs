using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

public partial class FrameworkElement
{
	/// <summary>
	/// Measures the children and returns the size this element needs. A subclass (typically a <c>Panel</c>) that
	/// overrides it drives its own layout: it calls <c>Measure</c> on each child and reports the desired size, as in
	/// WinUI. It takes effect only on a class that derives directly from <c>Panel</c>; on a subclass of a stock
	/// panel or control it is not called (a Debug trace says so once per type). The default returns an empty size.
	/// </summary>
	protected virtual Size MeasureOverride(Size availableSize) => default;

	/// <summary>
	/// Positions the children and returns the size actually used. A subclass that overrides it calls <c>Arrange</c> on
	/// each child; the GTK widgets are then placed at the arranged rectangles. Same limits as
	/// <see cref="MeasureOverride"/>; the returned size is ignored (the final size is used). The default returns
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

	static readonly ConcurrentDictionary<Type, bool> _warnedLayout = new ConcurrentDictionary<Type, bool>();

	/// <summary>Routes the peer's layout passes to the overrides when the class has them.</summary>
	void HookLayoutOverrides()
	{
		if (!OverridesLayout)
			return;
		if (Peer is not HostedPanel host)
		{
			if (_warnedLayout.TryAdd(GetType(), true))
				Debug.WriteLine(GetType().FullName + " overrides MeasureOverride or ArrangeOverride, which only"
					+ " take effect on a class deriving directly from Panel; they are ignored here.");
			return;
		}
		host.Measurer = size => ToWpfSize(MeasureOverride(new Size(size.Width, size.Height)));
		host.Arranger = size => ToWpfSize(ArrangeOverride(new Size(size.Width, size.Height)));
	}

	static Wpf.Size ToWpfSize(Size size) => new Wpf.Size(size.Width, size.Height);
}
