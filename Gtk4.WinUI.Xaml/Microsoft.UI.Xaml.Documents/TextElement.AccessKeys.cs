using System.Collections.Generic;
using Microsoft.UI.Xaml.Input;
using global::Windows.Foundation;

namespace Microsoft.UI.Xaml.Documents;

/// <summary>
/// The access key members of a text element, taking part in the same display mode as the access keys of
/// <see cref="UIElement"/> (see <see cref="AccessKeyManager"/>): an element of a laid-out <c>TextBlock</c> or
/// <c>RichTextBlock</c> that has an <see cref="AccessKey"/> is shown, narrowed and invoked with the others. The default
/// action of a typed key is the click of a <see cref="Hyperlink"/>; any other text element only raises
/// <see cref="AccessKeyInvoked"/> (it takes no focus). The KeyTip* members are stored for the app, as on
/// <see cref="UIElement"/>: the layer draws no key tips.
/// </summary>
public partial class TextElement : IAccessKeyTarget
{
	TypedEventHandler<TextElement, AccessKeyDisplayRequestedEventArgs>? _accessKeyDisplayRequested;
	TypedEventHandler<TextElement, AccessKeyDisplayDismissedEventArgs>? _accessKeyDisplayDismissed;
	TypedEventHandler<TextElement, AccessKeyInvokedEventArgs>? _accessKeyInvoked;

	public static DependencyProperty AccessKeyProperty { get; } = DependencyProperty.Register(
		nameof(AccessKey), typeof(string), typeof(TextElement), new PropertyMetadata(string.Empty));

	public static DependencyProperty AccessKeyScopeOwnerProperty { get; } = DependencyProperty.Register(
		nameof(AccessKeyScopeOwner), typeof(DependencyObject), typeof(TextElement), new PropertyMetadata(null!));

	public static DependencyProperty ExitDisplayModeOnAccessKeyInvokedProperty { get; } = DependencyProperty.Register(
		nameof(ExitDisplayModeOnAccessKeyInvoked), typeof(bool), typeof(TextElement), new PropertyMetadata(true));

	public static DependencyProperty IsAccessKeyScopeProperty { get; } = DependencyProperty.Register(
		nameof(IsAccessKeyScope), typeof(bool), typeof(TextElement), new PropertyMetadata(false));

	public static DependencyProperty KeyTipHorizontalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(KeyTipHorizontalOffset), typeof(double), typeof(TextElement), new PropertyMetadata(0.0));

	public static DependencyProperty KeyTipPlacementModeProperty { get; } = DependencyProperty.Register(
		nameof(KeyTipPlacementMode), typeof(KeyTipPlacementMode), typeof(TextElement),
		new PropertyMetadata(KeyTipPlacementMode.Auto));

	public static DependencyProperty KeyTipVerticalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(KeyTipVerticalOffset), typeof(double), typeof(TextElement), new PropertyMetadata(0.0));

	/// <summary>The characters that invoke the element in access key display mode (case does not matter).</summary>
	public string AccessKey
	{
		get => (string)GetValue(AccessKeyProperty);
		set => SetValue(AccessKeyProperty, value);
	}

	/// <summary>An element that provides the access key scope for this one, wherever this one is in the tree.</summary>
	public DependencyObject AccessKeyScopeOwner
	{
		get => (DependencyObject)GetValue(AccessKeyScopeOwnerProperty);
		set => SetValue(AccessKeyScopeOwnerProperty, value);
	}

	/// <summary>Whether invoking the element leaves display mode; true is the default.</summary>
	public bool ExitDisplayModeOnAccessKeyInvoked
	{
		get => (bool)GetValue(ExitDisplayModeOnAccessKeyInvokedProperty);
		set => SetValue(ExitDisplayModeOnAccessKeyInvokedProperty, value);
	}

	/// <summary>Whether the access keys of the descendants form their own scope, entered by invoking this element.</summary>
	public bool IsAccessKeyScope
	{
		get => (bool)GetValue(IsAccessKeyScopeProperty);
		set => SetValue(IsAccessKeyScopeProperty, value);
	}

	/// <summary>Stored: the layer draws no key tips.</summary>
	public double KeyTipHorizontalOffset
	{
		get => (double)GetValue(KeyTipHorizontalOffsetProperty);
		set => SetValue(KeyTipHorizontalOffsetProperty, value);
	}

	/// <summary>Stored: the layer draws no key tips.</summary>
	public KeyTipPlacementMode KeyTipPlacementMode
	{
		get => (KeyTipPlacementMode)GetValue(KeyTipPlacementModeProperty);
		set => SetValue(KeyTipPlacementModeProperty, value);
	}

	/// <summary>Stored: the layer draws no key tips.</summary>
	public double KeyTipVerticalOffset
	{
		get => (double)GetValue(KeyTipVerticalOffsetProperty);
		set => SetValue(KeyTipVerticalOffsetProperty, value);
	}

	/// <summary>Raised when display mode starts or narrows to this element: show its key tip.</summary>
	public event TypedEventHandler<TextElement, AccessKeyDisplayRequestedEventArgs> AccessKeyDisplayRequested
	{
		add => _accessKeyDisplayRequested += value;
		remove => _accessKeyDisplayRequested -= value;
	}

	/// <summary>Raised when the key tip of this element is to be hidden.</summary>
	public event TypedEventHandler<TextElement, AccessKeyDisplayDismissedEventArgs> AccessKeyDisplayDismissed
	{
		add => _accessKeyDisplayDismissed += value;
		remove => _accessKeyDisplayDismissed -= value;
	}

	/// <summary>Raised when the access key of this element was typed.</summary>
	public event TypedEventHandler<TextElement, AccessKeyInvokedEventArgs> AccessKeyInvoked
	{
		add => _accessKeyInvoked += value;
		remove => _accessKeyInvoked -= value;
	}

	/// <summary>The text elements nested in this one (a span's inlines, a paragraph's inlines).</summary>
	internal virtual IEnumerable<TextElement> NestedTextElements => global::System.Array.Empty<TextElement>();

	/// <summary>Access key members change nothing the text control draws, so the inlines are not rebuilt for them.</summary>
	internal static bool IsAccessKeyMember(DependencyProperty dp) =>
		dp == AccessKeyProperty || dp == AccessKeyScopeOwnerProperty || dp == ExitDisplayModeOnAccessKeyInvokedProperty
		|| dp == IsAccessKeyScopeProperty || dp == KeyTipHorizontalOffsetProperty || dp == KeyTipPlacementModeProperty
		|| dp == KeyTipVerticalOffsetProperty;

	/// <summary>The top level text elements of <paramref name="host"/> (a TextBlock or RichTextBlock; else none).</summary>
	internal static IEnumerable<TextElement> RootsIn(UIElement host) => host switch
	{
		Controls.TextBlock block => block.Inlines,
		Controls.RichTextBlock rich => rich.Blocks,
		_ => global::System.Array.Empty<TextElement>(),
	};

	void IAccessKeyTarget.RaiseAccessKeyDisplayRequested(string pressedKeys) =>
		_accessKeyDisplayRequested?.Invoke(this, new AccessKeyDisplayRequestedEventArgs(pressedKeys));

	void IAccessKeyTarget.RaiseAccessKeyDisplayDismissed() =>
		_accessKeyDisplayDismissed?.Invoke(this, new AccessKeyDisplayDismissedEventArgs());

	void IAccessKeyTarget.RaiseAccessKeyInvoked(AccessKeyInvokedEventArgs args) => _accessKeyInvoked?.Invoke(this, args);

	void IAccessKeyTarget.InvokeAccessKeyDefault() => InvokeAccessKeyDefaultCore();

	/// <summary>What a typed access key does when no handler took it; only a link has an action.</summary>
	internal virtual void InvokeAccessKeyDefaultCore()
	{
	}
}
