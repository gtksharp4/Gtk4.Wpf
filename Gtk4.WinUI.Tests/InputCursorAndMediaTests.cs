using System;
using System.IO;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>System cursors, the element sound settings and the animated bitmap.</summary>
public class InputCursorAndMediaTests : GtkTestBase
{
	sealed class CursorCanvas : Canvas
	{
		public InputCursor? Cursor
		{
			get => ProtectedCursor;
			set => ProtectedCursor = value!;
		}
	}

	[Theory]
	[InlineData(InputSystemCursorShape.Arrow, "default")]
	[InlineData(InputSystemCursorShape.Hand, "pointer")]
	[InlineData(InputSystemCursorShape.IBeam, "text")]
	[InlineData(InputSystemCursorShape.Wait, "wait")]
	[InlineData(InputSystemCursorShape.Cross, "crosshair")]
	[InlineData(InputSystemCursorShape.SizeWestEast, "ew-resize")]
	[InlineData(InputSystemCursorShape.SizeNorthSouth, "ns-resize")]
	[InlineData(InputSystemCursorShape.UniversalNo, "not-allowed")]
	[InlineData(InputSystemCursorShape.Help, "help")]
	public void A_system_cursor_reaches_the_peer_as_the_matching_GTK_cursor(InputSystemCursorShape shape, string gtkName)
	{
		Run(() =>
		{
			var element = new CursorCanvas();
			var cursor = InputSystemCursor.Create(shape);
			Assert.Equal(shape, cursor.CursorShape);
			element.Cursor = cursor;
			Assert.Same(cursor, element.Cursor);
			Assert.Equal(gtkName, element.Peer.Cursor!.ToString());
		});
	}

	[Fact]
	public void Clearing_the_cursor_clears_the_peer_cursor_and_undefined_shapes_are_refused()
	{
		Run(() =>
		{
			var element = new CursorCanvas { Cursor = InputSystemCursor.Create(InputSystemCursorShape.Hand) };
			element.Cursor = null;
			Assert.Null(element.Peer.Cursor);
			Assert.Throws<ArgumentException>(() => InputSystemCursor.Create((InputSystemCursorShape)99));
			InputSystemCursor.Create(InputSystemCursorShape.Pin).Dispose();
		});
	}

	[Fact]
	public void ElementSoundPlayer_keeps_its_settings_and_plays_nothing()
	{
		var state = ElementSoundPlayer.State;
		var volume = ElementSoundPlayer.Volume;
		try
		{
			Assert.Equal(1.0, volume);
			ElementSoundPlayer.State = ElementSoundPlayerState.On;
			ElementSoundPlayer.Volume = 0.25;
			ElementSoundPlayer.SpatialAudioMode = ElementSpatialAudioMode.Off;
			Assert.Equal(ElementSoundPlayerState.On, ElementSoundPlayer.State);
			Assert.Equal(0.25, ElementSoundPlayer.Volume);
			Assert.Equal(ElementSpatialAudioMode.Off, ElementSoundPlayer.SpatialAudioMode);
			ElementSoundPlayer.Volume = 7;
			Assert.Equal(1.0, ElementSoundPlayer.Volume);
			ElementSoundPlayer.Volume = -1;
			Assert.Equal(0.0, ElementSoundPlayer.Volume);
			ElementSoundPlayer.Play(ElementSoundKind.Invoke);
			ElementSoundPlayer.Volume = double.NaN;
			Assert.Equal(0.0, ElementSoundPlayer.Volume);
			Assert.Throws<ArgumentOutOfRangeException>(() => ElementSoundPlayer.Play((ElementSoundKind)99));
		}
		finally
		{
			ElementSoundPlayer.State = state;
			ElementSoundPlayer.Volume = volume;
			ElementSoundPlayer.SpatialAudioMode = ElementSpatialAudioMode.Auto;
		}
	}

	// A two-frame GIF: a 1x1 image whose frames use palette index 0 and 1, 20 ms apart.
	internal static readonly byte[] TwoFrameGif =
	{
		0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01, 0x00, 0x01, 0x00, 0x80, 0x00, 0x00,
		0x00, 0x00, 0x00, 0xFF, 0xFF, 0xFF,
		0x21, 0xF9, 0x04, 0x00, 0x02, 0x00, 0x00, 0x00,
		0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00, 0x02, 0x02, 0x44, 0x01, 0x00,
		0x21, 0xF9, 0x04, 0x00, 0x02, 0x00, 0x00, 0x00,
		0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00, 0x02, 0x02, 0x4C, 0x01, 0x00,
		0x3B,
	};

	static string WriteGif(byte[] bytes)
	{
		string path = Path.Combine(Path.GetTempPath(), "gtk4winui-" + Guid.NewGuid().ToString("N") + ".gif");
		File.WriteAllBytes(path, bytes);
		return path;
	}

	[Fact]
	public void The_frame_delays_come_from_the_graphic_control_extensions()
	{
		var delays = BitmapImage.FrameDelays(TwoFrameGif);
		Assert.Equal(new[] { 20, 20 }, delays);
		var tiny = (byte[])TwoFrameGif.Clone();
		tiny[23] = 0;
		Assert.Equal(100, BitmapImage.FrameDelays(tiny)[0]);
	}

	[Fact]
	public void An_animated_GIF_reports_IsAnimatedBitmap_and_Play_advances_the_frames_until_Stop()
	{
		Run(() =>
		{
			string path = WriteGif(TwoFrameGif);
			try
			{
				var image = new BitmapImage { AutoPlay = false, UriSource = new Uri(path) };
				Assert.True(image.IsAnimatedBitmap);
				Assert.False(image.IsPlaying);
				int changes = 0;
				image.PeerSourceChanged += () => changes++;
				image.Play();
				Assert.True(image.IsPlaying);
				Assert.True(Pump(() => changes >= 2, 3000), "the frames did not advance");
				image.Stop();
				Assert.False(image.IsPlaying);
				int stopped = changes;
				Pump(() => false, 200);
				Assert.Equal(stopped, changes);
			}
			finally
			{
				File.Delete(path);
			}
		});
	}

	[Fact]
	public void AutoPlay_starts_the_animation_when_the_image_loads()
	{
		Run(() =>
		{
			string path = WriteGif(TwoFrameGif);
			try
			{
				var image = new BitmapImage { UriSource = new Uri(path) };
				Assert.True(image.AutoPlay);
				Assert.True(image.IsPlaying);
				image.Stop();
			}
			finally
			{
				File.Delete(path);
			}
		});
	}

	[Fact]
	public void A_still_image_is_not_animated_and_Play_does_nothing()
	{
		Run(() =>
		{
			var image = new BitmapImage();
			Assert.False(image.IsAnimatedBitmap);
			image.Play();
			Assert.False(image.IsPlaying);
			image.Stop();
		});
	}
}
