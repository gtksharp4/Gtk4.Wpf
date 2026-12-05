namespace Windows.ApplicationModel.DataTransfer;

public static partial class Clipboard
{
	/// <summary>
	/// Places the content on the clipboard. The options (history, roaming) are accepted and have no effect, since
	/// the layer has neither; the result is true, as for a successful placement.
	/// </summary>
	public static bool SetContentWithOptions(DataPackage content, ClipboardContentOptions options)
	{
		SetContent(content);
		return true;
	}
}
