using System;
using Windows.Foundation;

namespace Microsoft.UI.Xaml;

/// <summary>How <see cref="UIElement.StartBringIntoView(BringIntoViewOptions)"/> places the target.</summary>
public sealed class BringIntoViewOptions
{
	public BringIntoViewOptions()
	{
	}

	public bool AnimationDesired { get; set; }

	public double HorizontalAlignmentRatio { get; set; } = double.NaN;

	public double HorizontalOffset { get; set; }

	public Rect? TargetRect { get; set; }

	public double VerticalAlignmentRatio { get; set; } = double.NaN;

	public double VerticalOffset { get; set; }
}

/// <summary>Data of <see cref="UIElement.BringIntoViewRequested"/>.</summary>
public sealed class BringIntoViewRequestedEventArgs : RoutedEventArgs
{
	internal BringIntoViewRequestedEventArgs(UIElement target, Rect targetRect, BringIntoViewOptions? options)
	{
		TargetElement = target;
		TargetRect = targetRect;
		AnimationDesired = options?.AnimationDesired ?? false;
		HorizontalAlignmentRatio = options?.HorizontalAlignmentRatio ?? double.NaN;
		HorizontalOffset = options?.HorizontalOffset ?? 0;
		VerticalAlignmentRatio = options?.VerticalAlignmentRatio ?? double.NaN;
		VerticalOffset = options?.VerticalOffset ?? 0;
	}

	public bool AnimationDesired { get; set; }

	public bool Handled { get; set; }

	public double HorizontalAlignmentRatio { get; }

	public double HorizontalOffset { get; set; }

	public UIElement TargetElement { get; set; }

	public Rect TargetRect { get; set; }

	public double VerticalAlignmentRatio { get; }

	public double VerticalOffset { get; set; }
}

public partial class UIElement
{
	TypedEventHandler<UIElement, BringIntoViewRequestedEventArgs>? _bringIntoViewRequested;

	/// <summary>Raised on this element and each ancestor, in turn, by <see cref="StartBringIntoView()"/>.</summary>
	public event TypedEventHandler<UIElement, BringIntoViewRequestedEventArgs> BringIntoViewRequested
	{
		add => _bringIntoViewRequested += value;
		remove => _bringIntoViewRequested -= value;
	}

	/// <summary>Scrolls the ancestor scroll viewers by the least distance that shows the element.</summary>
	public void StartBringIntoView() => StartBringIntoView(null);

	/// <summary>
	/// Raises <see cref="BringIntoViewRequested"/> up the tree. Every ScrollViewer ancestor whose request no handler
	/// marked handled scrolls to reveal the target rectangle: by the least distance without options, otherwise to the
	/// alignment ratios (0 is the leading edge, 1 the trailing edge) shifted by the offsets. Scrolling is immediate:
	/// <c>AnimationDesired</c> is passed to handlers but not acted on.
	/// </summary>
	public void StartBringIntoView(BringIntoViewOptions? options)
	{
		var rect = options?.TargetRect ?? new Rect(0, 0, Peer.ActualWidth, Peer.ActualHeight);
		var args = new BringIntoViewRequestedEventArgs(this, rect, options) { OriginalSource = this };
		for (DependencyObject? node = this; node != null; node = (node as FrameworkElement)?.ParentCore)
		{
			if (node is not UIElement element)
				continue;
			element._bringIntoViewRequested?.Invoke(element, args);
			element.InvokeHandledToo(BringIntoViewRequestedEvent, args);
			if (args.Handled)
			{
				InvokeHandledTooAbove(element, BringIntoViewRequestedEvent, args);
				return;
			}
			if (element is Controls.ScrollViewer viewer)
				viewer.Reveal(args);
#if !GTK4_UWP
			else if (element is Controls.ScrollView view)
				view.Reveal(args);
#endif
		}
	}
}
