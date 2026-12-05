using System;
using System.IO;
using System.Reflection;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Windows.Media.Core;
using Windows.Media.Playback;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>ms-appx media sources, MediaPlayerElement in XAML and the player state against Play and AutoPlay.</summary>
public class MediaReviewFixTests : GtkTestBase
{
	static MediaPlayer Opening(Action<MediaPlayer>? before = null)
	{
		var player = new MediaPlayer();
		before?.Invoke(player);
		player.Source = MediaSource.CreateFromUri(new Uri("https://example.invalid/clip.mp4"));
		return player;
	}

	[Fact]
	public void An_ms_appx_uri_is_opened_from_the_file_it_names()
	{
		string name = "gtk4winui-media-" + Guid.NewGuid().ToString("N") + ".wav";
		string path = Path.Combine(AppContext.BaseDirectory, name);
		File.WriteAllBytes(path, new byte[4]);
		try
		{
			var uri = new Uri("ms-appx:///" + name);
			var source = MediaSource.CreateFromUri(uri);
			Assert.Equal(uri, source.Uri);
			Assert.True(source.Location.IsFile);
			Assert.Equal(path, source.Location.LocalPath, ignoreCase: true);
			source.OpenAsync().AsTask().Wait(TestContext.Current.CancellationToken);
			Assert.Equal(MediaSourceState.Opened, source.State);
		}
		finally
		{
			File.Delete(path);
		}
	}

	[Fact]
	public void A_missing_ms_appx_file_fails_to_open()
	{
		var source = MediaSource.CreateFromUri(new Uri("ms-appx:///Assets/gtk4winui-missing.mp4"));
		var error = Assert.Throws<AggregateException>(() => source.OpenAsync().AsTask().Wait(TestContext.Current.CancellationToken));
		Assert.IsType<FileNotFoundException>(error.InnerException);
		Assert.Equal(MediaSourceState.Failed, source.State);
	}

	[Fact]
	public void A_missing_ms_appx_file_raises_MediaFailed_in_the_player()
	{
		Run(() =>
		{
			using var player = new MediaPlayer();
			MediaPlayerFailedEventArgs? failure = null;
			player.MediaFailed += (s, e) => failure = e;
			player.SetUriSource(new Uri("ms-appx:///Assets/gtk4winui-missing.mp4"));
			Assert.True(Pump(() => failure != null, 5000));
			Assert.IsAssignableFrom<IOException>(failure!.ExtendedErrorCode);
		});
	}

	[Fact]
	public void ConvertValue_turns_a_uri_into_a_MediaSource_for_IMediaPlaybackSource()
	{
		var source = Assert.IsType<MediaSource>(
			XamlBindingHelper.ConvertValue(typeof(IMediaPlaybackSource), "ms-appx:///Assets/x.mp4"));
		Assert.Equal(new Uri("ms-appx:///Assets/x.mp4"), source.Uri);
	}

	[Fact]
	public void A_MediaPlayerElement_declared_in_XAML_gets_its_source_and_AutoPlay()
	{
		const string body = "<MediaPlayerElement x:Name=\"Player\" Source=\"ms-appx:///Assets/none.mp4\" AutoPlay=\"True\"/>";
		const string code = "namespace GenApp { public sealed partial class Sample : Microsoft.UI.Xaml.Controls.Page "
			+ "{ public Sample() { InitializeComponent(); } } }";
		var type = GeneratedPage.Build(GeneratedPage.Xaml(body), code);
		Run(() =>
		{
			var page = Activator.CreateInstance(type)!;
			var element = (MediaPlayerElement)type.GetField("Player", BindingFlags.Instance | BindingFlags.Public
				| BindingFlags.NonPublic)!.GetValue(page)!;
			var source = Assert.IsType<MediaSource>(element.Source);
			Assert.Equal(new Uri("ms-appx:///Assets/none.mp4"), source.Uri);
			Assert.True(element.MediaPlayer.AutoPlay);
			Assert.Same(source, element.MediaPlayer.Source);
			element.MediaPlayer.Dispose();
		});
	}

	[Fact]
	public void AutoPlay_set_after_the_source_plays_when_the_source_opens()
	{
		Run(() =>
		{
			using var player = Opening();
			player.AutoPlay = true;
			Assert.Equal(MediaPlayerState.Opening, player.CurrentState);
			player.Opened();
			Assert.Equal(MediaPlayerState.Playing, player.CurrentState);
		});
	}

	[Fact]
	public void Play_before_the_source_opens_plays_when_it_opens()
	{
		Run(() =>
		{
			using var player = Opening();
			player.Play();
			Assert.Equal(MediaPlayerState.Opening, player.CurrentState);
			player.Opened();
			Assert.Equal(MediaPlayerState.Playing, player.CurrentState);
		});
	}

	[Fact]
	public void Pause_before_the_source_opens_cancels_the_request_and_no_request_opens_paused()
	{
		Run(() =>
		{
			using var paused = Opening(p => p.AutoPlay = true);
			paused.Pause();
			paused.Opened();
			Assert.Equal(MediaPlayerState.Paused, paused.CurrentState);
			using var idle = Opening();
			idle.Opened();
			Assert.Equal(MediaPlayerState.Paused, idle.CurrentState);
		});
	}
}
