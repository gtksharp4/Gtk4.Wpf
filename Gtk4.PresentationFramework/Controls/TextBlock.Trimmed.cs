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

	// Pango reports whether the layout actually ellipsized. A label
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
		return _label.Width > 0 && _label.Layout.IsEllipsized;
	}
}
