using System;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public sealed partial class Popup
{
	bool _standinOf;
	Action? _standinClose;

	/// <summary>
	/// The entry that <c>VisualTreeHelper.GetOpenPopups</c> reports for an overlay the layer shows itself (dialog,
	/// flyout, tool tip). It is open from the start, hosts nothing and does not reparent <paramref name="child"/>;
	/// setting IsOpen to false runs <paramref name="close"/>.
	/// </summary>
	internal static Popup CreateStandin(UIElement? child, Action? close)
	{
		var popup = new Popup { _standinOf = true, _standinClose = close };
		popup.SetValue(ChildProperty, child!);
		popup.SetValue(IsOpenProperty, true);
		return popup;
	}

	void OnStandinChanged(DependencyPropertyChangedEventArgs e)
	{
		if (e.Property == IsOpenProperty && e.NewValue is false)
			_standinClose?.Invoke();
	}
}
