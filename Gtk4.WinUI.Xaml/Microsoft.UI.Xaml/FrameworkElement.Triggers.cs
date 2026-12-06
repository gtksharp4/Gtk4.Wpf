using System;

namespace Microsoft.UI.Xaml;

public partial class FrameworkElement
{
	TriggerCollection? _triggers;

	/// <summary>The identifier of <c>FrameworkElement.Loaded</c>, the one event an <see cref="EventTrigger"/> accepts.</summary>
	internal static RoutedEvent LoadedEvent { get; } = new RoutedEvent(
		"Loaded", typeof(RoutedEventHandler),
		(e, d) => ((FrameworkElement)e).Loaded += (RoutedEventHandler)d,
		(e, d) => ((FrameworkElement)e).Loaded -= (RoutedEventHandler)d);

	/// <summary>
	/// The triggers of the element. An <see cref="EventTrigger"/> on <c>Loaded</c> runs its actions each time the
	/// element is loaded, in the order they were added.
	/// </summary>
	public TriggerCollection Triggers => _triggers ??= new TriggerCollection(this);
}
