using System;
using System.IO;
using System.Text;
using Gtk4.WinUI.Tests;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Xunit;

namespace Gtk4.Uwp.Tests;

/// <summary>
/// The UWP MediaElement. Whether the GTK runtime can decode a file differs per OS (the Windows runtime has no
/// backend), so the playback tests accept either outcome of opening and check that each is reported correctly.
/// </summary>
public sealed class MediaElementTests : GtkTestBase
{
	static string WriteWav(int seconds = 2)
	{
		string path = Path.Combine(Path.GetTempPath(), "gtk4uwp-media-" + Guid.NewGuid().ToString("N") + ".wav");
		const int rate = 8000;
		var data = new byte[rate * 2 * seconds];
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

	[Fact]
	public void A_new_element_has_the_UWP_defaults()
	{
		Run(() =>
		{
			var media = new MediaElement();
			Assert.Equal(0.5, media.Volume);
			Assert.True(media.AutoPlay);
			Assert.False(media.IsMuted);
			Assert.False(media.IsLooping);
			Assert.False(media.AreTransportControlsEnabled);
			Assert.Null(media.Source);
			Assert.Equal(MediaElementState.Closed, media.CurrentState);
			Assert.Equal(TimeSpan.Zero, media.Position);
			Assert.False(media.NaturalDuration.HasTimeSpan);
			Assert.Empty(media.Markers);
			Assert.Equal(Stretch.Uniform, media.Stretch);
			// Without a source the transport methods do nothing.
			media.Play();
			media.Pause();
			media.Stop();
			Assert.Equal(MediaElementState.Closed, media.CurrentState);
		});
	}

	[Fact]
	public void Volume_IsMuted_and_IsLooping_reach_the_player_and_VolumeChanged_is_raised()
	{
		Run(() =>
		{
			var media = new MediaElement();
			int changes = 0;
			media.VolumeChanged += (s, e) => changes++;
			media.AutoPlay = false;
			Assert.Equal(0, changes);
			media.Source = new Uri(
				System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gtk4uwp-none-" + Guid.NewGuid() + ".mp4"));
			media.Volume = 0.25;
			media.IsMuted = true;
			media.IsLooping = true;
			Assert.Equal(0.25, media.Volume);
			Assert.True(media.IsMuted);
			Assert.True(media.IsLooping);
			Assert.True(changes >= 1);
		});
	}

	[Fact]
	public void Markers_hold_their_time_text_and_type()
	{
		Run(() =>
		{
			var media = new MediaElement();
			var marker = new TimelineMarker { Time = TimeSpan.FromSeconds(1.5), Text = "chapter", Type = "TEXT" };
			media.Markers.Add(marker);
			Assert.Same(marker, Assert.Single(media.Markers));
			Assert.Equal(TimeSpan.FromSeconds(1.5), media.Markers[0].Time);
			Assert.Equal("chapter", media.Markers[0].Text);
			Assert.Equal("TEXT", media.Markers[0].Type);
			Assert.True(media.Markers.Remove(marker));
			Assert.Empty(media.Markers);
			Assert.Throws<ArgumentNullException>(() => media.Markers.Add(null!));
		});
	}

	[Fact]
	public void A_file_source_either_opens_or_fails_and_the_state_follows()
	{
		Run(() =>
		{
			string path = WriteWav();
			try
			{
				var media = new MediaElement { AutoPlay = false };
				bool opened = false;
				ExceptionRoutedEventArgs? failure = null;
				var states = new System.Collections.Generic.List<MediaElementState>();
				media.MediaOpened += (s, e) => opened = true;
				media.MediaFailed += (s, e) => failure = e;
				media.CurrentStateChanged += (s, e) => states.Add(media.CurrentState);
				media.Source = new Uri(path);
				Assert.Equal(MediaElementState.Opening, media.CurrentState);
				Assert.True(Pump(() => opened || failure != null, 5000), "The source neither opened nor failed.");
				if (failure != null)
				{
					Assert.NotEmpty(failure.ErrorMessage);
					Assert.Equal(MediaElementState.Closed, media.CurrentState);
					return;
				}
				Assert.Equal(MediaElementState.Paused, media.CurrentState);
				Assert.True(media.NaturalDuration.HasTimeSpan);
				media.Play();
				Assert.Equal(MediaElementState.Playing, media.CurrentState);
				media.Stop();
				Assert.Equal(MediaElementState.Stopped, media.CurrentState);
				Assert.Equal(TimeSpan.Zero, media.Position);
				Assert.Contains(MediaElementState.Opening, states);
			}
			finally
			{
				File.Delete(path);
			}
		});
	}

	[Fact]
	public void A_missing_file_raises_MediaFailed_with_a_message()
	{
		Run(() =>
		{
			var media = new MediaElement();
			ExceptionRoutedEventArgs? failure = null;
			media.MediaFailed += (s, e) => failure = e;
			media.Source = new Uri(Path.Combine(Path.GetTempPath(), "gtk4uwp-missing-" + Guid.NewGuid().ToString("N") + ".mp4"));
			Assert.True(Pump(() => failure != null, 5000));
			Assert.NotEmpty(failure!.ErrorMessage);
			Assert.Equal(MediaElementState.Closed, media.CurrentState);
		});
	}

	[Fact]
	public void MarkerReached_is_raised_as_playback_passes_a_marker()
	{
		Run(() =>
		{
			string path = WriteWav(3);
			try
			{
				var media = new MediaElement();
				var early = new TimelineMarker { Time = TimeSpan.FromMilliseconds(300), Text = "early" };
				media.Markers.Add(early);
				TimelineMarker? reached = null;
				bool opened = false;
				bool failed = false;
				media.MarkerReached += (s, e) => reached = e.Marker;
				media.MediaOpened += (s, e) => opened = true;
				media.MediaFailed += (s, e) => failed = true;
				media.Source = new Uri(path);
				Assert.True(Pump(() => opened || failed, 5000));
				if (failed)
					Assert.Skip("This GTK runtime cannot decode the test file.");
				Assert.True(Pump(() => reached != null, 5000), "The marker was not reached.");
				Assert.Same(early, reached);
				media.Stop();
			}
			finally
			{
				File.Delete(path);
			}
		});
	}

	[Fact]
	public void Enabling_the_transport_controls_creates_them_and_shows_them_over_the_video()
	{
		Run(() =>
		{
			var media = new MediaElement { Width = 320, Height = 200, AutoPlay = false, AreTransportControlsEnabled = true };
			var controls = media.TransportControls;
			Assert.NotNull(controls);
			Assert.Same(controls, media.TransportControls);
			var window = Window.Current;
			window.NoActivate = true;
			window.Content = media;
			window.Activate();
			try
			{
				Assert.True(Pump(() => media.Peer.IsLoaded && media.ActualWidth > 0), "The element was not laid out.");
				Assert.True(Pump(() => controls.Peer.IsLoaded), "The transport controls were not loaded.");
			}
			finally
			{
				window.Close();
			}
		});
	}
}
