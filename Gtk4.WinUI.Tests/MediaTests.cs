using System;
using System.IO;
using System.Text;
using Microsoft.UI.Xaml.Controls;
using Windows.Media.Core;
using Windows.Media.Playback;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// MediaPlayer and MediaPlayerElement. Whether the GTK runtime can decode the file differs per OS (the Windows runtime
/// has no backend), so these tests accept either outcome of opening and check that each is reported correctly.
/// </summary>
public class MediaTests : GtkTestBase
{
	static string WriteWav()
	{
		string path = Path.Combine(Path.GetTempPath(), "gtk4winui-media-" + Guid.NewGuid().ToString("N") + ".wav");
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

	[Fact]
	public void A_file_source_either_opens_or_fails_with_SourceNotSupported()
	{
		Run(() =>
		{
			string path = WriteWav();
			try
			{
				using var player = new MediaPlayer();
				bool opened = false;
				MediaPlayerFailedEventArgs? failure = null;
				player.MediaOpened += (s, e) => opened = true;
				player.MediaFailed += (s, e) => failure = e;
				var source = MediaSource.CreateFromUri(new Uri(path));
				player.Source = source;
				Assert.Same(source, player.Source);
				Assert.Equal(MediaPlayerState.Opening, player.CurrentState);
				Assert.True(Pump(() => opened || failure != null, 5000), "The source neither opened nor failed.");
				if (failure != null)
				{
					Assert.Equal(MediaPlayerError.SourceNotSupported, failure.Error);
					Assert.NotEmpty(failure.ErrorMessage);
					Assert.NotNull(failure.ExtendedErrorCode);
					Assert.Equal(MediaPlayerState.Closed, player.CurrentState);
				}
				else
				{
					Assert.True(player.NaturalDuration > TimeSpan.FromMilliseconds(500));
					Assert.Equal(player.NaturalDuration, source.Duration);
					player.Play();
					Assert.Equal(MediaPlayerState.Playing, player.CurrentState);
					player.Pause();
					Assert.Equal(MediaPlayerState.Paused, player.CurrentState);
				}
			}
			finally
			{
				File.Delete(path);
			}
		});
	}

	[Fact]
	public void A_missing_file_raises_MediaFailed()
	{
		Run(() =>
		{
			using var player = new MediaPlayer();
			MediaPlayerFailedEventArgs? failure = null;
			player.MediaFailed += (s, e) => failure = e;
			player.SetUriSource(new Uri(Path.Combine(Path.GetTempPath(), "gtk4winui-no-such-file.wav")));
			Assert.True(Pump(() => failure != null, 5000));
			Assert.Equal(MediaPlayerError.SourceNotSupported, failure!.Error);
			Assert.IsAssignableFrom<IOException>(failure.ExtendedErrorCode);
		});
	}

	[Fact]
	public void The_player_checks_its_source_clamps_the_volume_and_closes_with_a_null_source()
	{
		Run(() =>
		{
			var player = new MediaPlayer();
			Assert.Equal(1.0, player.Volume);
			player.Volume = 3;
			Assert.Equal(1.0, player.Volume);
			player.Volume = -1;
			Assert.Equal(0.0, player.Volume);
			int volumeChanges = 0, muteChanges = 0, sourceChanges = 0;
			player.VolumeChanged += (s, e) => volumeChanges++;
			player.IsMutedChanged += (s, e) => muteChanges++;
			player.SourceChanged += (s, e) => sourceChanges++;
			player.Volume = 0.5;
			player.IsMuted = true;
			Assert.True(player.IsMuted);
			Assert.Equal((1, 1), (volumeChanges, muteChanges));
			Assert.Throws<ArgumentException>(() => player.Source = new Other());
			player.Source = null;
			Assert.Equal(MediaPlayerState.Closed, player.CurrentState);
			Assert.Equal(1, sourceChanges);
			player.Play();
			player.Dispose();
			Assert.Throws<ObjectDisposedException>(() => player.Play());
		});
	}

	sealed class Other : IMediaPlaybackSource
	{
	}

	[Fact]
	public void The_element_creates_its_player_on_demand_and_plays_its_Source_through_it()
	{
		Run(() =>
		{
			var element = new MediaPlayerElement { AutoPlay = true };
			var source = MediaSource.CreateFromUri(new Uri("https://example.invalid/clip.mp4"));
			element.Source = source;
			Assert.NotNull(element.MediaPlayer);
			Assert.Same(source, element.MediaPlayer.Source);
			Assert.Same(element.MediaPlayer, element.MediaPlayer);
			Assert.True(element.MediaPlayer.AutoPlay);
			Assert.Same(element.MediaPlayer, element.GetValue(MediaPlayerElement.MediaPlayerProperty));
		});
	}

	[Fact]
	public void SetMediaPlayer_shows_the_given_player_and_does_not_dispose_it()
	{
		Run(() =>
		{
			var element = new MediaPlayerElement();
			var own = element.MediaPlayer;
			var given = new MediaPlayer();
			element.SetMediaPlayer(given);
			Assert.Same(given, element.MediaPlayer);
			Assert.Throws<ObjectDisposedException>(() => own.Play());
			Assert.Same(given.Engine, ((System.Windows.Controls.ContentControl)element.Peer).Content);
			element.SetMediaPlayer(null!);
			Assert.Null(((System.Windows.Controls.ContentControl)element.Peer).Content);
			given.Play();
			given.Dispose();
		});
	}

	[Fact]
	public void The_remaining_properties_are_stored_with_their_real_defaults()
	{
		Run(() =>
		{
			var element = new MediaPlayerElement();
			Assert.False(element.AreTransportControlsEnabled);
			Assert.False(element.AutoPlay);
			Assert.False(element.IsFullWindow);
			Assert.Equal(Microsoft.UI.Xaml.Media.Stretch.Uniform, element.Stretch);
			element.AreTransportControlsEnabled = true;
			element.Stretch = Microsoft.UI.Xaml.Media.Stretch.Fill;
			Assert.True(element.AreTransportControlsEnabled);
			Assert.Equal(Microsoft.UI.Xaml.Media.Stretch.Fill, element.Stretch);
		});
	}
}
