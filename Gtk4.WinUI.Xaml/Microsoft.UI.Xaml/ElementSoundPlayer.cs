using System;

namespace Microsoft.UI.Xaml;

public enum ElementSoundKind
{
	Focus = 0,
	Invoke = 1,
	Show = 2,
	Hide = 3,
	MovePrevious = 4,
	MoveNext = 5,
	GoBack = 6,
}

public enum ElementSoundMode
{
	Default = 0,
	FocusOnly = 1,
	Off = 2,
}

public enum ElementSoundPlayerState
{
	Auto = 0,
	Off = 1,
	On = 2,
}

public enum ElementSpatialAudioMode
{
	Auto = 0,
	Off = 1,
	On = 2,
}

/// <summary>
/// The sound settings of the app. The layer has no sound assets and plays nothing: <see cref="State"/>,
/// <see cref="Volume"/> and <see cref="SpatialAudioMode"/> keep what the app sets, and <see cref="Play"/> returns
/// without a sound, as it does on a device with the sounds off.
/// </summary>
public static class ElementSoundPlayer
{
	static double _volume = 1.0;

	public static ElementSoundPlayerState State { get; set; } = ElementSoundPlayerState.Auto;

	public static ElementSpatialAudioMode SpatialAudioMode { get; set; } = ElementSpatialAudioMode.Auto;

	/// <summary>The volume from 0 (silent) to 1 (full); values outside the range are clamped.</summary>
	public static double Volume
	{
		get => _volume;
		set => _volume = Math.Max(0.0, Math.Min(1.0, value));
	}

	public static void Play(ElementSoundKind sound)
	{
	}
}
