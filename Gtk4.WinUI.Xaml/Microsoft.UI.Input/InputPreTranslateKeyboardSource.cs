using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.UI.Content;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using global::Windows.System;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Input;

/// <summary>
/// The keyboard of an island before the keys are translated and routed. The real type has no managed member besides
/// <see cref="GetForIsland"/> (a native host sets its handler through COM interop), so the layer's hook is internal:
/// <see cref="Hook"/> runs before the island's <see cref="InputKeyboardSource"/> events and before any element sees the
/// key, for the key down and key up of the window that hosts the island; a hook that returns true handles the key, and
/// the key then goes no further.
/// </summary>
public sealed class InputPreTranslateKeyboardSource : InputObject
{
	static readonly ConditionalWeakTable<ContentIsland, InputPreTranslateKeyboardSource> _sources =
		new ConditionalWeakTable<ContentIsland, InputPreTranslateKeyboardSource>();

	static readonly ConditionalWeakTable<Window, List<InputPreTranslateKeyboardSource>> _byWindow =
		new ConditionalWeakTable<Window, List<InputPreTranslateKeyboardSource>>();

	InputPreTranslateKeyboardSource()
	{
	}

	public static InputPreTranslateKeyboardSource GetForIsland(ContentIsland island)
	{
		if (island == null)
			throw new ArgumentNullException(nameof(island));
		return _sources.GetValue(island, key =>
		{
			var source = new InputPreTranslateKeyboardSource();
			if (key.RootWindow is { } window)
				_byWindow.GetOrCreateValue(window).Add(source);
			return source;
		});
	}

	/// <summary>Called with the virtual key and whether it is a release; returns true to handle the key.</summary>
	internal Func<VirtualKey, bool, bool>? Hook { get; set; }

	/// <summary>Runs the hooks of the sources of <paramref name="window"/>; true when one handled the key.</summary>
	internal static bool Raise(Window window, WpfInput.KeyEventArgs e, bool up)
	{
		if (!_byWindow.TryGetValue(window, out var sources))
			return false;
		var key = KeyMap.ToVirtualKey(e.SystemKey != WpfInput.Key.None ? e.SystemKey : e.Key);
		bool handled = false;
		foreach (var source in sources.ToArray())
			handled |= source.Hook?.Invoke(key, up) == true;
		return handled;
	}
}
