using System;
using System.IO;
using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Media.Core;
using Windows.Media.Playback;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// MediaTransportControls and the TransportControls of a MediaPlayerElement. Whether the GTK runtime can decode a file
/// differs per OS (the Windows runtime has none), so the tests that need a playing source drive the player through its
/// internal open step, and the one that opens a real file accepts either outcome and checks that each is shown.
/// </summary>
public class MediaTransportControlsTests : GtkTestBase
{
	static void Click(Button button) => ((WpfC.Button)button.Peer).AutomationClick();

	static MediaSource Source() => MediaSource.CreateFromUri(new Uri("file:///nonexistent-transport-test.wav"));

	static string WriteWav()
	{
		string path = Path.Combine(Path.GetTempPath(), "gtk4winui-transport-" + Guid.NewGuid().ToString("N") + ".wav");
		const int rate = 8000;
		var data = new byte[rate * 2];
		using var writer = new BinaryWriter(File.Create(path), Encoding.ASCII);
		writer.Write(Encoding.ASCII.GetBytes("RIFF"));
		writer.Write(36 + data.Length);
		writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
		writer.Write(16);
		writer.Write((short)1);
		writer.Write((short)1);
		writer.Write(rate);
		writer.Write(rate * 2);
		writer.Write((short)2);
		writer.Write((short)16);
		writer.Write(Encoding.ASCII.GetBytes("data"));
		writer.Write(data.Length);
		writer.Write(data);
		return path;
	}

	// A controls instance attached to a player that has a source and is opened (paused), as a backend would leave it.
	static (MediaTransportControls Controls, MediaPlayer Player) Opened()
	{
		var player = new MediaPlayer { Source = Source() };
		player.Opened();
		var controls = new MediaTransportControls();
		controls.Attach(player, null);
		return (controls, player);
	}

	[Fact]
	public void The_defaults_are_those_documented_for_the_real_control()
	{
		Run(() =>
		{
			var c = new MediaTransportControls();
			Assert.False(c.IsCompact);
			Assert.False(c.IsFastForwardButtonVisible);
			Assert.False(c.IsFastForwardEnabled);
			Assert.False(c.IsFastRewindButtonVisible);
			Assert.False(c.IsFastRewindEnabled);
			Assert.False(c.IsNextTrackButtonVisible);
			Assert.False(c.IsPreviousTrackButtonVisible);
			Assert.False(c.IsPlaybackRateButtonVisible);
			Assert.False(c.IsPlaybackRateEnabled);
			Assert.False(c.IsRepeatButtonVisible);
			Assert.False(c.IsRepeatEnabled);
			Assert.True(c.IsSeekBarVisible);
			Assert.True(c.IsSeekEnabled);
			Assert.False(c.IsSkipBackwardButtonVisible);
			Assert.False(c.IsSkipBackwardEnabled);
			Assert.False(c.IsSkipForwardButtonVisible);
			Assert.False(c.IsSkipForwardEnabled);
			Assert.False(c.IsStopButtonVisible);
			Assert.False(c.IsStopEnabled);
			Assert.True(c.IsVolumeButtonVisible);
			Assert.True(c.IsVolumeEnabled);
			Assert.True(c.IsZoomButtonVisible);
			Assert.True(c.IsZoomEnabled);
			Assert.True(c.ShowAndHideAutomatically);
			Assert.Equal(FastPlayFallbackBehaviour.Skip, c.FastPlayFallbackBehaviour);
		});
	}

	[Fact]
	public void The_visible_flags_show_and_hide_the_buttons()
	{
		Run(() =>
		{
			var c = new MediaTransportControls();
			Assert.Equal(Visibility.Visible, c.PlayPauseButton.Visibility);
			Assert.Equal(Visibility.Visible, c.MuteButton.Visibility);
			Assert.Equal(Visibility.Visible, c.ZoomButton.Visibility);
			Assert.Equal(Visibility.Visible, c.SeekRow.Visibility);
			Assert.Equal(Visibility.Collapsed, c.StopButton.Visibility);
			Assert.Equal(Visibility.Collapsed, c.RepeatButton.Visibility);
			c.IsStopButtonVisible = true;
			c.IsRepeatButtonVisible = true;
			c.IsSkipBackwardButtonVisible = true;
			c.IsSkipForwardButtonVisible = true;
			c.IsPreviousTrackButtonVisible = true;
			c.IsNextTrackButtonVisible = true;
			c.IsPlaybackRateButtonVisible = true;
			c.IsVolumeButtonVisible = false;
			c.IsZoomButtonVisible = false;
			c.IsSeekBarVisible = false;
			Assert.Equal(Visibility.Visible, c.StopButton.Visibility);
			Assert.Equal(Visibility.Visible, c.RepeatButton.Visibility);
			Assert.Equal(Visibility.Visible, c.SkipBackwardButton.Visibility);
			Assert.Equal(Visibility.Visible, c.SkipForwardButton.Visibility);
			Assert.Equal(Visibility.Visible, c.PreviousTrackButton.Visibility);
			Assert.Equal(Visibility.Visible, c.NextTrackButton.Visibility);
			Assert.Equal(Visibility.Visible, c.PlaybackRateButton.Visibility);
			Assert.Equal(Visibility.Collapsed, c.MuteButton.Visibility);
			Assert.Equal(Visibility.Collapsed, c.VolumeSlider.Visibility);
			Assert.Equal(Visibility.Collapsed, c.ZoomButton.Visibility);
			Assert.Equal(Visibility.Collapsed, c.SeekRow.Visibility);
		});
	}

	[Fact]
	public void Without_a_player_play_and_seek_are_disabled()
	{
		Run(() =>
		{
			var c = new MediaTransportControls();
			Assert.False(c.PlayPauseButton.IsEnabled);
			Assert.False(c.SeekSlider.IsEnabled);
			Assert.False(c.MuteButton.IsEnabled);
			Assert.False(c.ZoomButton.IsEnabled);
			Assert.Equal("0:00", c.PositionText);
			Assert.Equal("0:00", c.DurationText);
		});
	}

	[Fact]
	public void Play_and_pause_drive_the_player_and_follow_its_state()
	{
		Run(() =>
		{
			var (c, player) = Opened();
			Assert.Equal(MediaPlayerState.Paused, player.CurrentState);
			Assert.True(c.PlayPauseButton.IsEnabled);
			Assert.Equal("\u25B6", c.PlayPauseButton.Content);
			Click(c.PlayPauseButton);
			Assert.Equal(MediaPlayerState.Playing, player.CurrentState);
			Assert.Equal("\u23F8", c.PlayPauseButton.Content);
			Click(c.PlayPauseButton);
			Assert.Equal(MediaPlayerState.Paused, player.CurrentState);
			Assert.Equal("\u25B6", c.PlayPauseButton.Content);
			player.Play();
			Assert.Equal("\u23F8", c.PlayPauseButton.Content);
			player.Pause();
			Assert.Equal("\u25B6", c.PlayPauseButton.Content);
		});
	}

	[Fact]
	public void A_failed_source_disables_play_until_another_source_is_set()
	{
		Run(() =>
		{
			var (c, player) = Opened();
			Assert.True(c.PlayPauseButton.IsEnabled);
			// The failure the Windows runtime reports for any file, raised as the player raises it.
			typeof(MediaPlayer).GetMethod("Failed", System.Reflection.BindingFlags.Instance
				| System.Reflection.BindingFlags.NonPublic)!.Invoke(player, new object[] { new InvalidOperationException("x") });
			Assert.False(c.PlayPauseButton.IsEnabled);
			Assert.False(c.SeekSlider.IsEnabled);
			player.Source = Source();
			Assert.True(c.PlayPauseButton.IsEnabled);
		});
	}

	[Fact]
	public void Stop_pauses_and_returns_to_the_start_when_it_is_shown_and_enabled()
	{
		Run(() =>
		{
			var (c, player) = Opened();
			Assert.False(c.StopButton.IsEnabled);
			c.IsStopButtonVisible = true;
			Assert.False(c.StopButton.IsEnabled);
			c.IsStopEnabled = true;
			Assert.True(c.StopButton.IsEnabled);
			player.Play();
			Click(c.StopButton);
			Assert.Equal(MediaPlayerState.Paused, player.CurrentState);
			Assert.Equal(TimeSpan.Zero, player.Position);
		});
	}

	[Fact]
	public void Repeat_toggles_looping_when_it_is_enabled()
	{
		Run(() =>
		{
			var (c, player) = Opened();
			c.IsRepeatButtonVisible = true;
			Assert.False(c.RepeatButton.IsEnabled);
			c.IsRepeatEnabled = true;
			Assert.True(c.RepeatButton.IsEnabled);
			Assert.False(player.IsLoopingEnabled);
			Click(c.RepeatButton);
			Assert.True(player.IsLoopingEnabled);
			Assert.Equal(1, c.RepeatButton.Opacity);
			Click(c.RepeatButton);
			Assert.False(player.IsLoopingEnabled);
			Assert.True(c.RepeatButton.Opacity < 1);
		});
	}

	[Fact]
	public void Volume_and_mute_follow_and_drive_the_player()
	{
		Run(() =>
		{
			var (c, player) = Opened();
			Assert.Equal(100, c.VolumeSlider.Value);
			c.VolumeSlider.Value = 40;
			Assert.Equal(0.4, player.Volume, 3);
			player.Volume = 0.75;
			Assert.Equal(75, c.VolumeSlider.Value, 3);
			Assert.Equal("\u266B", c.MuteButton.Content);
			Click(c.MuteButton);
			Assert.True(player.IsMuted);
			Assert.Equal("\u2715", c.MuteButton.Content);
			Click(c.MuteButton);
			Assert.False(player.IsMuted);
			c.IsVolumeEnabled = false;
			Assert.False(c.VolumeSlider.IsEnabled);
			Assert.False(c.MuteButton.IsEnabled);
		});
	}

	[Fact]
	public void Track_buttons_and_the_rate_button_stay_disabled_because_the_player_cannot_do_them()
	{
		Run(() =>
		{
			var (c, _) = Opened();
			c.IsPreviousTrackButtonVisible = true;
			c.IsNextTrackButtonVisible = true;
			c.IsPlaybackRateButtonVisible = true;
			c.IsPlaybackRateEnabled = true;
			Assert.False(c.PreviousTrackButton.IsEnabled);
			Assert.False(c.NextTrackButton.IsEnabled);
			Assert.False(c.PlaybackRateButton.IsEnabled);
		});
	}

	[Fact]
	public void The_fast_play_fallback_hides_or_disables_the_fast_buttons()
	{
		Run(() =>
		{
			var (c, _) = Opened();
			c.IsFastForwardButtonVisible = true;
			c.IsFastRewindButtonVisible = true;
			c.IsFastForwardEnabled = true;
			c.IsFastRewindEnabled = true;
			Assert.Equal(Visibility.Visible, c.FastForwardButton.Visibility);
			Assert.Equal(Visibility.Visible, c.FastRewindButton.Visibility);
			c.FastPlayFallbackBehaviour = FastPlayFallbackBehaviour.Hide;
			Assert.Equal(Visibility.Collapsed, c.FastForwardButton.Visibility);
			Assert.Equal(Visibility.Collapsed, c.FastRewindButton.Visibility);
			c.FastPlayFallbackBehaviour = FastPlayFallbackBehaviour.Disable;
			Assert.Equal(Visibility.Visible, c.FastForwardButton.Visibility);
			Assert.False(c.FastForwardButton.IsEnabled);
			Assert.False(c.FastRewindButton.IsEnabled);
		});
	}

	[Fact]
	public void Show_and_Hide_toggle_the_controls_and_a_paused_player_shows_them()
	{
		Run(() =>
		{
			var (c, player) = Opened();
			Assert.True(c.IsShown);
			c.Hide();
			Assert.False(c.IsShown);
			c.Show();
			Assert.True(c.IsShown);
			c.Hide();
			player.Play();
			player.Pause();
			Assert.True(c.IsShown);
			c.ShowAndHideAutomatically = false;
			c.Hide();
			player.Play();
			player.Pause();
			Assert.False(c.IsShown);
		});
	}

	[Fact]
	public void IsCompact_puts_the_seek_bar_in_the_row_of_the_buttons()
	{
		Run(() =>
		{
			var c = new MediaTransportControls();
			Assert.NotEqual(WpfC.Grid.GetRow(c.SeekRow.Peer), WpfC.Grid.GetRow(c.ButtonRow.Peer));
			c.IsCompact = true;
			Assert.Equal(WpfC.Grid.GetRow(c.SeekRow.Peer), WpfC.Grid.GetRow(c.ButtonRow.Peer));
			Assert.NotEqual(WpfC.Grid.GetColumn(c.SeekRow.Peer), WpfC.Grid.GetColumn(c.ButtonRow.Peer));
			c.IsCompact = false;
			Assert.NotEqual(WpfC.Grid.GetRow(c.SeekRow.Peer), WpfC.Grid.GetRow(c.ButtonRow.Peer));
		});
	}

	[Fact]
	public void The_element_shows_its_controls_over_the_video_when_they_are_enabled()
	{
		Run(() =>
		{
			var element = new MediaPlayerElement();
			Assert.False(element.AreTransportControlsEnabled);
			var controls = element.TransportControls;
			Assert.NotNull(controls);
			Assert.Same(controls, element.TransportControls);
			Assert.False(Contains(element, controls));
			element.AreTransportControlsEnabled = true;
			Assert.NotNull(element.MediaPlayer);
			Assert.True(Contains(element, controls));
			Assert.True(controls.ZoomButton.IsEnabled);
			element.AreTransportControlsEnabled = false;
			Assert.False(Contains(element, controls));
		});
	}

	[Fact]
	public void Enabling_the_controls_creates_default_ones_and_they_drive_the_element_player()
	{
		Run(() =>
		{
			var element = new MediaPlayerElement { Source = Source(), AreTransportControlsEnabled = true };
			var controls = element.TransportControls;
			element.MediaPlayer.Opened();
			Assert.True(controls.PlayPauseButton.IsEnabled);
			Click(controls.PlayPauseButton);
			Assert.Equal(MediaPlayerState.Playing, element.MediaPlayer.CurrentState);
			// Another player replaces the first: the controls follow it.
			var other = new MediaPlayer { Source = Source() };
			other.Opened();
			element.SetMediaPlayer(other);
			Click(controls.PlayPauseButton);
			Assert.Equal(MediaPlayerState.Playing, other.CurrentState);
		});
	}

	sealed class CustomControls : MediaTransportControls
	{
	}

	[Fact]
	public void A_derived_controls_instance_can_be_set_and_replaces_the_default()
	{
		Run(() =>
		{
			var element = new MediaPlayerElement { AreTransportControlsEnabled = true };
			var first = element.TransportControls;
			var custom = new CustomControls { IsCompact = true };
			element.TransportControls = custom;
			Assert.Same(custom, element.TransportControls);
			Assert.True(Contains(element, custom));
			Assert.False(Contains(element, first));
			custom.Attach(element.MediaPlayer, element);
			Assert.True(custom.ZoomButton.IsEnabled);
		});
	}

	[Fact]
	public void The_zoom_button_toggles_the_stretch_of_the_element()
	{
		Run(() =>
		{
			var element = new MediaPlayerElement { AreTransportControlsEnabled = true };
			var controls = element.TransportControls;
			Assert.Equal(Stretch.Uniform, element.Stretch);
			Click(controls.ZoomButton);
			Assert.Equal(Stretch.UniformToFill, element.Stretch);
			Click(controls.ZoomButton);
			Assert.Equal(Stretch.Uniform, element.Stretch);
			controls.IsZoomEnabled = false;
			Assert.False(controls.ZoomButton.IsEnabled);
		});
	}

	[Fact]
	public void A_real_file_either_opens_and_enables_the_seek_bar_or_fails_and_leaves_play_disabled()
	{
		Run(() =>
		{
			string path = WriteWav();
			try
			{
				var element = new MediaPlayerElement { AreTransportControlsEnabled = true };
				var controls = element.TransportControls;
				var player = element.MediaPlayer;
				bool opened = false, failed = false;
				player.MediaOpened += (s, e) => opened = true;
				player.MediaFailed += (s, e) => failed = true;
				element.Source = MediaSource.CreateFromUri(new Uri(path));
				Assert.True(Pump(() => opened || failed, 5000), "The source neither opened nor failed.");
				if (failed)
				{
					Assert.False(controls.PlayPauseButton.IsEnabled);
					Assert.False(controls.SeekSlider.IsEnabled);
				}
				else
				{
					Assert.True(controls.PlayPauseButton.IsEnabled);
					Assert.True(controls.SeekSlider.IsEnabled);
					Assert.True(controls.SeekSlider.Maximum > 0);
					Assert.NotEqual("0:00", controls.DurationText);
					controls.IsSkipForwardButtonVisible = true;
					controls.IsSkipForwardEnabled = true;
					Assert.True(controls.SkipForwardButton.IsEnabled);
					Click(controls.SkipForwardButton);
					Assert.True(player.Position > TimeSpan.Zero);
				}
			}
			finally
			{
				File.Delete(path);
			}
		});
	}

	[Fact]
	public void DropoutOrder_is_stored_per_element()
	{
		Run(() =>
		{
			var element = new Border();
			Assert.Null(MediaTransportControlsHelper.GetDropoutOrder(element));
			MediaTransportControlsHelper.SetDropoutOrder(element, 3);
			Assert.Equal(3, MediaTransportControlsHelper.GetDropoutOrder(element));
			MediaTransportControlsHelper.SetDropoutOrder(element, null);
			Assert.Null(MediaTransportControlsHelper.GetDropoutOrder(element));
			Assert.Throws<ArgumentNullException>(() => MediaTransportControlsHelper.GetDropoutOrder(null!));
		});
	}

	// Whether the peer of the controls is in the stage the element shows.
	static bool Contains(MediaPlayerElement element, MediaTransportControls controls) =>
		((WpfC.ContentControl)element.Peer).Content is WpfC.Grid stage && stage.Children.Contains(controls.Peer);

	[Fact]
	public void The_pointer_over_the_element_brings_hidden_controls_back_and_leaving_hides_them_while_playing()
	{
		Run(() =>
		{
			var element = new MediaPlayerElement { Source = Source(), AreTransportControlsEnabled = true };
			var controls = element.TransportControls;
			element.MediaPlayer.Opened();
			element.MediaPlayer.Play();
			controls.Hide();
			Assert.False(controls.IsShown);
			element.Peer.SimulateMouseEnterForTest();
			Assert.True(controls.IsShown);
			element.Peer.SimulateMouseLeaveForTest();
			Assert.False(controls.IsShown);
			controls.ShowAndHideAutomatically = false;
			element.Peer.SimulateMouseEnterForTest();
			Assert.False(controls.IsShown);
		});
	}
}
