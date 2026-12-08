namespace Windows.UI.Core;

/// <summary>
/// The Windows SDK core window. A WinUI 3 desktop <c>Window</c> has none, and the real <c>Window.CoreWindow</c> returns null
/// for it, which the layer matches. The type exists only so that member can be declared: it has no members and no public
/// constructor, so nothing in the layer creates one.
/// </summary>
public sealed class CoreWindow
{
	internal CoreWindow()
	{
	}
}

/// <summary>
/// The Windows SDK core dispatcher. A WinUI 3 <c>Window</c> has none (the real <c>Window.Dispatcher</c> returns null; the
/// dispatcher of WinUI 3 is the <c>DispatcherQueue</c>). The type exists only so that member can be declared: it has no
/// members and no public constructor.
/// </summary>
public sealed class CoreDispatcher
{
	internal CoreDispatcher()
	{
	}
}
