namespace Microsoft.UI.Windowing;

public enum TitleBarTheme
{
	Legacy = 0,
	UseDefaultAppMode = 1,
	Light = 2,
	Dark = 3,
}

public sealed partial class AppWindowTitleBar
{
	/// <summary>
	/// The preferred theme of the title bar. Stored and readable: the title bar the layer draws takes the window's
	/// requested theme (and the caption-button colours), and the GTK window frame has no separate theme setting.
	/// </summary>
	public TitleBarTheme PreferredTheme { get; set; } = TitleBarTheme.UseDefaultAppMode;
}
