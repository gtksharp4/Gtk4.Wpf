using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

/// <summary>
/// WPF's scroll-bar commands. Templates name them (<c>Command="ScrollBar.LineUpCommand"</c> in the Fluent
/// ScrollBar template); class command bindings move <see cref="Value"/> and raise <see cref="Scroll"/> with the
/// matching <see cref="ScrollEventType"/>, as WPF's ScrollBar.OnScrollCommand does.
/// </summary>
/// <remarks>Gap: <see cref="ScrollHereCommand"/> has no context-menu point to scroll to, so it does nothing.</remarks>
public partial class ScrollBar
{
	/// <summary>Scrolls up by <see cref="SmallChange"/>.</summary>
	public static readonly RoutedCommand LineUpCommand = new RoutedCommand("LineUp", typeof(ScrollBar));

	/// <summary>Scrolls down by a small change.</summary>
	public static readonly RoutedCommand LineDownCommand = new RoutedCommand("LineDown", typeof(ScrollBar));

	/// <summary>Scrolls left by a small change.</summary>
	public static readonly RoutedCommand LineLeftCommand = new RoutedCommand("LineLeft", typeof(ScrollBar));

	/// <summary>Scrolls right by a small change.</summary>
	public static readonly RoutedCommand LineRightCommand = new RoutedCommand("LineRight", typeof(ScrollBar));

	/// <summary>Scrolls up by a large change.</summary>
	public static readonly RoutedCommand PageUpCommand = new RoutedCommand("PageUp", typeof(ScrollBar));

	/// <summary>Scrolls down by a large change.</summary>
	public static readonly RoutedCommand PageDownCommand = new RoutedCommand("PageDown", typeof(ScrollBar));

	/// <summary>Scrolls left by a large change.</summary>
	public static readonly RoutedCommand PageLeftCommand = new RoutedCommand("PageLeft", typeof(ScrollBar));

	/// <summary>Scrolls right by a large change.</summary>
	public static readonly RoutedCommand PageRightCommand = new RoutedCommand("PageRight", typeof(ScrollBar));

	/// <summary>Scrolls to the end (the maximum).</summary>
	public static readonly RoutedCommand ScrollToEndCommand = new RoutedCommand("ScrollToEnd", typeof(ScrollBar));

	/// <summary>Scrolls to the start (the minimum).</summary>
	public static readonly RoutedCommand ScrollToHomeCommand = new RoutedCommand("ScrollToHome", typeof(ScrollBar));

	/// <summary>Scrolls to the right end.</summary>
	public static readonly RoutedCommand ScrollToRightEndCommand =
		new RoutedCommand("ScrollToRightEnd", typeof(ScrollBar));

	/// <summary>Scrolls to the left end.</summary>
	public static readonly RoutedCommand ScrollToLeftEndCommand =
		new RoutedCommand("ScrollToLeftEnd", typeof(ScrollBar));

	/// <summary>Scrolls to the top.</summary>
	public static readonly RoutedCommand ScrollToTopCommand = new RoutedCommand("ScrollToTop", typeof(ScrollBar));

	/// <summary>Scrolls to the bottom.</summary>
	public static readonly RoutedCommand ScrollToBottomCommand =
		new RoutedCommand("ScrollToBottom", typeof(ScrollBar));

	/// <summary>Scrolls horizontally to the offset in the command parameter.</summary>
	public static readonly RoutedCommand ScrollToHorizontalOffsetCommand =
		new RoutedCommand("ScrollToHorizontalOffset", typeof(ScrollBar));

	/// <summary>Scrolls vertically to the offset in the command parameter.</summary>
	public static readonly RoutedCommand ScrollToVerticalOffsetCommand =
		new RoutedCommand("ScrollToVerticalOffset", typeof(ScrollBar));

	/// <summary>Scrolls horizontally to the offset in the command parameter (deferred scrolling).</summary>
	public static readonly RoutedCommand DeferScrollToHorizontalOffsetCommand =
		new RoutedCommand("DeferScrollToHorizontalOffset", typeof(ScrollBar));

	/// <summary>Scrolls vertically to the offset in the command parameter (deferred scrolling).</summary>
	public static readonly RoutedCommand DeferScrollToVerticalOffsetCommand =
		new RoutedCommand("DeferScrollToVerticalOffset", typeof(ScrollBar));

	/// <summary>Scrolls to the point where the context menu was opened.</summary>
	public static readonly RoutedCommand ScrollHereCommand = new RoutedCommand("ScrollHere", typeof(ScrollBar));

	static ScrollBar()
	{
		Bind(LineUpCommand, ScrollEventType.SmallDecrement, s => s.Value - s.SmallChange);
		Bind(LineLeftCommand, ScrollEventType.SmallDecrement, s => s.Value - s.SmallChange);
		Bind(LineDownCommand, ScrollEventType.SmallIncrement, s => s.Value + s.SmallChange);
		Bind(LineRightCommand, ScrollEventType.SmallIncrement, s => s.Value + s.SmallChange);
		Bind(PageUpCommand, ScrollEventType.LargeDecrement, s => s.Value - s.LargeChange);
		Bind(PageLeftCommand, ScrollEventType.LargeDecrement, s => s.Value - s.LargeChange);
		Bind(PageDownCommand, ScrollEventType.LargeIncrement, s => s.Value + s.LargeChange);
		Bind(PageRightCommand, ScrollEventType.LargeIncrement, s => s.Value + s.LargeChange);
		Bind(ScrollToHomeCommand, ScrollEventType.First, s => s.Minimum);
		Bind(ScrollToTopCommand, ScrollEventType.First, s => s.Minimum);
		Bind(ScrollToLeftEndCommand, ScrollEventType.First, s => s.Minimum);
		Bind(ScrollToEndCommand, ScrollEventType.Last, s => s.Maximum);
		Bind(ScrollToBottomCommand, ScrollEventType.Last, s => s.Maximum);
		Bind(ScrollToRightEndCommand, ScrollEventType.Last, s => s.Maximum);
		BindOffset(ScrollToHorizontalOffsetCommand, ScrollEventType.EndScroll);
		BindOffset(ScrollToVerticalOffsetCommand, ScrollEventType.EndScroll);
		BindOffset(DeferScrollToHorizontalOffsetCommand, ScrollEventType.ThumbTrack);
		BindOffset(DeferScrollToVerticalOffsetCommand, ScrollEventType.ThumbTrack);
		CommandManager.RegisterClassCommandBinding(typeof(ScrollBar), new CommandBinding(ScrollHereCommand,
			(_, e) => e.Handled = true, (_, e) => e.CanExecute = true));
	}

	static void Bind(RoutedCommand command, ScrollEventType type, Func<ScrollBar, double> target) =>
		CommandManager.RegisterClassCommandBinding(typeof(ScrollBar), new CommandBinding(command,
			(sender, e) => ((ScrollBar)sender).ScrollTo(type, target((ScrollBar)sender)),
			(_, e) => e.CanExecute = true));

	static void BindOffset(RoutedCommand command, ScrollEventType type) =>
		CommandManager.RegisterClassCommandBinding(typeof(ScrollBar), new CommandBinding(command,
			(sender, e) =>
			{
				if (e.Parameter is IConvertible offset)
					((ScrollBar)sender).ScrollTo(type,
						offset.ToDouble(System.Globalization.CultureInfo.InvariantCulture));
			},
			(_, e) => e.CanExecute = true));

	void ScrollTo(ScrollEventType type, double value)
	{
		Value = Math.Max(Minimum, Math.Min(Maximum, value));
		Scroll?.Invoke(this, new ScrollEventArgs(type, Value));
	}
}
