using Microsoft.UI.Xaml.Input;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	KeyEventHandler? _previewKeyDown;
	KeyEventHandler? _previewKeyUp;
	bool _previewKeyDownHooked;
	bool _previewKeyUpHooked;

	/// <summary>Raised on the way down to the focused element, before KeyDown (the tunnelling counterpart).</summary>
	public event KeyEventHandler PreviewKeyDown
	{
		add
		{
			_previewKeyDown += value;
			if (_previewKeyDownHooked) return;
			_previewKeyDownHooked = true;
			Peer.PreviewKeyDown += (s, e) => RaiseKey(e, _ => { }, _previewKeyDown, false);
		}
		remove => _previewKeyDown -= value;
	}

	public event KeyEventHandler PreviewKeyUp
	{
		add
		{
			_previewKeyUp += value;
			if (_previewKeyUpHooked) return;
			_previewKeyUpHooked = true;
			Peer.PreviewKeyUp += (s, e) => RaiseKey(e, _ => { }, _previewKeyUp, true);
		}
		remove => _previewKeyUp -= value;
	}
}
