using System;

namespace Microsoft.Windows.BadgeNotifications;

/// <summary>Where a badge goes (an app icon on a launcher); none exists unless a test or the host installs one.</summary>
interface IBadgeBackend
{
	void SetCount(uint count);

	void SetGlyph(BadgeNotificationGlyph glyph);

	void Clear();
}

/// <summary>
/// The badge on the app's taskbar or dock icon. GTK 4 has no portable way to draw one, so the calls only record the
/// badge (<see cref="Count"/>, <see cref="Glyph"/>) and hand it to a backend when one is installed.
/// </summary>
public sealed class BadgeNotificationManager
{
	BadgeNotificationManager()
	{
	}

	public static BadgeNotificationManager Current { get; } = new BadgeNotificationManager();

	internal static IBadgeBackend? Backend { get; set; }

	/// <summary>The last count set; zero when none or after <see cref="ClearBadge"/>.</summary>
	internal uint Count { get; private set; }

	/// <summary>The last glyph set; <see cref="BadgeNotificationGlyph.None"/> when none.</summary>
	internal BadgeNotificationGlyph Glyph { get; private set; }

	public void SetBadgeAsCount(uint notificationCount)
	{
		if (notificationCount == 0)
		{
			ClearBadge();
			return;
		}
		Count = notificationCount;
		Glyph = BadgeNotificationGlyph.None;
		Backend?.SetCount(notificationCount);
	}

	public void SetBadgeAsGlyph(BadgeNotificationGlyph glyphValue)
	{
		if (!Enum.IsDefined(typeof(BadgeNotificationGlyph), glyphValue))
			throw new ArgumentOutOfRangeException(nameof(glyphValue));
		if (glyphValue == BadgeNotificationGlyph.None)
		{
			ClearBadge();
			return;
		}
		Glyph = glyphValue;
		Count = 0;
		Backend?.SetGlyph(glyphValue);
	}

	public void ClearBadge()
	{
		Count = 0;
		Glyph = BadgeNotificationGlyph.None;
		Backend?.Clear();
	}
}
