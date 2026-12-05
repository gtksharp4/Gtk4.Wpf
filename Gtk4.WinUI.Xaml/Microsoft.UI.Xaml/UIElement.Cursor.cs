using Microsoft.UI.Input;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	InputCursor? _protectedCursor;

	/// <summary>The cursor shown over the element; null shows the cursor of the element below.</summary>
	protected InputCursor ProtectedCursor
	{
		get => _protectedCursor!;
		set
		{
			_protectedCursor = value;
			Peer.Cursor = value?.ToWpf();
		}
	}
}
