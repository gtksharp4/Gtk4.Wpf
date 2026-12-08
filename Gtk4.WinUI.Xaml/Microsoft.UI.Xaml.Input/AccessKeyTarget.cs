using System;
using Microsoft.UI.Xaml.Documents;

namespace Microsoft.UI.Xaml.Input;

/// <summary>
/// What the access key manager sees of an element that has an access key: a <see cref="UIElement"/> or a
/// <see cref="TextElement"/>. A wrapper rather than an interface, so no public type gains an interface the real one lacks.
/// </summary>
sealed class AccessKeyTarget : IEquatable<AccessKeyTarget>
{
	readonly UIElement? _element;
	readonly TextElement? _text;

	AccessKeyTarget(UIElement? element, TextElement? text)
	{
		_element = element;
		_text = text;
	}

	public static AccessKeyTarget Of(UIElement element) => new AccessKeyTarget(element, null);

	public static AccessKeyTarget Of(TextElement element) => new AccessKeyTarget(null, element);

	/// <summary>The target for an <c>AccessKeyScopeOwner</c> value; null when it is neither kind of element.</summary>
	public static AccessKeyTarget? From(DependencyObject? owner) => owner switch
	{
		UIElement element => Of(element),
		TextElement text => Of(text),
		_ => null,
	};

	/// <summary>The UI element, null for a text element (which gets no drawn key tip).</summary>
	public UIElement? Element => _element;

	public string AccessKey => _element?.AccessKey ?? _text!.AccessKey;

	public bool IsAccessKeyScope => _element?.IsAccessKeyScope ?? _text!.IsAccessKeyScope;

	public bool ExitDisplayModeOnAccessKeyInvoked =>
		_element?.ExitDisplayModeOnAccessKeyInvoked ?? _text!.ExitDisplayModeOnAccessKeyInvoked;

	public void RaiseAccessKeyDisplayRequested(string pressedKeys)
	{
		if (_element != null)
			_element.RaiseAccessKeyDisplayRequested(pressedKeys);
		else
			_text!.RaiseAccessKeyDisplayRequested(pressedKeys);
	}

	public void RaiseAccessKeyDisplayDismissed()
	{
		if (_element != null)
			_element.RaiseAccessKeyDisplayDismissed();
		else
			_text!.RaiseAccessKeyDisplayDismissed();
	}

	public void RaiseAccessKeyInvoked(AccessKeyInvokedEventArgs args)
	{
		if (_element != null)
			_element.RaiseAccessKeyInvoked(args);
		else
			_text!.RaiseAccessKeyInvoked(args);
	}

	/// <summary>What the key does when no handler took it.</summary>
	public void InvokeAccessKeyDefault()
	{
		if (_element != null)
			_element.InvokeAccessKeyDefault();
		else
			_text!.InvokeAccessKeyDefaultCore();
	}

	object Source => (object?)_element ?? _text!;

	public bool Equals(AccessKeyTarget? other) => other != null && ReferenceEquals(Source, other.Source);

	public override bool Equals(object? obj) => Equals(obj as AccessKeyTarget);

	public override int GetHashCode() => global::System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Source);
}
