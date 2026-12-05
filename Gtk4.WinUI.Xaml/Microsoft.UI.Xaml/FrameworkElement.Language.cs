using System;
using Windows.Foundation;

namespace Microsoft.UI.Xaml;

public partial class FrameworkElement
{
	TypedEventHandler<FrameworkElement, object>? _loading;

	public static DependencyProperty LanguageProperty { get; } = DependencyProperty.Register(
		nameof(Language), typeof(string), typeof(FrameworkElement), new PropertyMetadata(string.Empty));

	/// <summary>The BCP-47 language tag of the element. Stored: the layer does not select resources by it.</summary>
	public string Language
	{
		get => (string?)GetValue(LanguageProperty) ?? string.Empty;
		set => SetValue(LanguageProperty, value ?? string.Empty);
	}

	/// <summary>
	/// The URI the element's XAML was loaded from. The layer's markup compiler emits code, not a loadable
	/// document, so no element knows its source: this is always null, a value the real property returns for an
	/// element not created from markup.
	/// </summary>
	public Uri BaseUri => null!;

	/// <summary>Raised when the element is added to a loaded tree, just before <see cref="Loaded"/>.</summary>
	public event TypedEventHandler<FrameworkElement, object> Loading
	{
		add
		{
			_loading += value;
			EnsureLoadedHook();
		}
		remove => _loading -= value;
	}

	void EnsureLoadedHook()
	{
		if (_loadedHooked) return;
		_loadedHooked = true;
		Peer.Loaded += (s, e) =>
		{
			_loading?.Invoke(this, null!);
			_loaded?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
		};
	}
}
