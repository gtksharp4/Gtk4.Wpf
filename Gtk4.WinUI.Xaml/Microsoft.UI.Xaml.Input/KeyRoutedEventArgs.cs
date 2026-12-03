using Windows.System;
using Windows.UI.Core;

namespace Microsoft.UI.Xaml.Input;

public delegate void KeyEventHandler(object sender, KeyRoutedEventArgs e);

public sealed class KeyRoutedEventArgs : RoutedEventArgs
{
	internal KeyRoutedEventArgs(VirtualKey key, CorePhysicalKeyStatus status, UIElement original)
	{
		Key = key;
		OriginalKey = key;
		KeyStatus = status;
		OriginalSource = original;
	}

	public string DeviceId => string.Empty;

	public bool Handled { get; set; }

	public VirtualKey Key { get; }

	public CorePhysicalKeyStatus KeyStatus { get; }

	public VirtualKey OriginalKey { get; }
}

public sealed class CharacterReceivedRoutedEventArgs : RoutedEventArgs
{
	internal CharacterReceivedRoutedEventArgs(char character, UIElement original)
	{
		Character = character;
		OriginalSource = original;
	}

	public char Character { get; }

	public bool Handled { get; set; }

	public CorePhysicalKeyStatus KeyStatus => default;
}
