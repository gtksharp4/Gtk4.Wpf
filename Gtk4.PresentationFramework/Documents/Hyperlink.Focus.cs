namespace System.Windows.Documents;

public partial class Hyperlink
{
	bool _linkIsTabStop = true;
	bool _linkFocused;

	/// <summary>Whether the link takes part in Tab navigation of the text block (see TextBlock.ApplyLinkTabStops).</summary>
	internal bool LinkIsTabStop
	{
		get => _linkIsTabStop;
		set
		{
			if (_linkIsTabStop == value) return;
			_linkIsTabStop = value;
			OwningTextBlock?.ApplyLinkTabStops();
		}
	}

	/// <summary>Whether the link has keyboard focus inside the label that shows it.</summary>
	internal bool IsLinkFocused => _linkFocused;

	/// <summary>Raised when <see cref="IsLinkFocused"/> changes; the argument is the new value.</summary>
	internal event Action<bool>? LinkFocusChanged;

	internal void SetLinkFocused(bool focused)
	{
		if (_linkFocused == focused) return;
		_linkFocused = focused;
		LinkFocusChanged?.Invoke(focused);
	}

	/// <summary>Gives the link keyboard focus in its text block; false when it is not shown in one.</summary>
	internal bool FocusLink(bool focusVisible) => OwningTextBlock?.FocusHyperlink(this, focusVisible) ?? false;
}
