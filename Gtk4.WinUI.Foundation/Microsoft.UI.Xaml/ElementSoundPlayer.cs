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
/// The system sounds of controls. The layer has no audio output: the volume, state and spatial mode are stored and
/// read back, and <see cref="Play"/> accepts its argument and makes no sound (a silent Auto or Off state is a
/// valid outcome of the real player).
/// </summary>
public sealed class ElementSoundPlayer
{
	static double _volume = 1.0;

	ElementSoundPlayer()
	{
	}

	/// <summary>The volume from 0 to 1; a value outside the range is clamped.</summary>
	public static double Volume
	{
		get => _volume;
		set => _volume = Math.Min(1.0, Math.Max(0.0, double.IsNaN(value) ? 0.0 : value));
	}

	public static ElementSoundPlayerState State { get; set; } = ElementSoundPlayerState.Auto;

	public static ElementSpatialAudioMode SpatialAudioMode { get; set; } = ElementSpatialAudioMode.Auto;

	public static void Play(ElementSoundKind sound)
	{
		if (!Enum.IsDefined(typeof(ElementSoundKind), sound))
			throw new ArgumentOutOfRangeException(nameof(sound));
	}
}
