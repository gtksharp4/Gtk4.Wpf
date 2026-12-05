using System;

namespace Windows.ApplicationModel.DataTransfer;

public static partial class Clipboard
{
	/// <summary>Never raised: the clipboard history is not available, see <see cref="IsHistoryEnabled"/>.</summary>
#pragma warning disable CS0067
	public static event EventHandler<object>? HistoryEnabledChanged;

	/// <summary>Never raised: the clipboard does not roam, see <see cref="IsRoamingEnabled"/>.</summary>
	public static event EventHandler<object>? RoamingEnabledChanged;
#pragma warning restore CS0067

	/// <summary>Always false: GTK has no clipboard history.</summary>
	public static bool IsHistoryEnabled() => false;

	/// <summary>Always false: the clipboard is not synchronised between devices.</summary>
	public static bool IsRoamingEnabled() => false;
}
