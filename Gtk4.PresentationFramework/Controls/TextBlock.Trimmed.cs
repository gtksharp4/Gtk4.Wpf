using System;

namespace System.Windows.Controls;

/// <summary>Reports whether the label's ellipsis actually shortens the text (consumed by the WinUI layer).</summary>
public partial class TextBlock
{
	bool _isTrimmed;

	/// <summary>True while the text is cut by an ellipsis at the label's current allocation.</summary>
	internal bool IsTrimmed => _isTrimmed;

	/// <summary>Raised after an allocation when <see cref="IsTrimmed"/> changed.</summary>
	internal event EventHandler? IsTrimmedChanged;

	// A single-line label ellipsizes when its unconstrained width exceeds the width GTK allocated to it. A label
	// that wraps is never reported as trimmed: GTK ellipsizes it only when a line limit is set.
	internal void UpdateIsTrimmed()
	{
		bool now = ComputeIsTrimmed();
		if (now == _isTrimmed) return;
		_isTrimmed = now;
		IsTrimmedChanged?.Invoke(this, EventArgs.Empty);
	}

	bool ComputeIsTrimmed()
	{
		if (_label == null || _label.Wrap || _label.Ellipsize == Pango.EllipsizeMode.None) return false;
		var layout = _label.Layout;
		int width = _label.Width * 1024;
		if (width <= 0) return false;
		var mode = layout.Ellipsize;
		layout.Ellipsize = Pango.EllipsizeMode.None;
		try
		{
			layout.GetExtents(out _, out var logical);
			return logical.Width > width;
		}
		finally
		{
			layout.Ellipsize = mode;
		}
	}
}
