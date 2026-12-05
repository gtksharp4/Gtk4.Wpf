using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Threading;
using WpfImaging = System.Windows.Media.Imaging;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media.Imaging;

/// <summary>
/// Animated GIF. The frames come from the layer's GIF decoder and are shown as it returns them (without disposal
/// compositing); the delay of each frame is read from the file, a delay of 10 ms or less showing for 100 ms as
/// browsers do. A file with one frame is not animated, and neither is any other format.
/// </summary>
public sealed partial class BitmapImage
{
	List<WpfMedia.ImageSource>? _frames;
	List<int>? _delays;
	DispatcherTimer? _timer;
	int _frame;

	public static DependencyProperty AutoPlayProperty { get; } = DependencyProperty.Register(
		nameof(AutoPlay), typeof(bool), typeof(BitmapImage), new PropertyMetadata(true));

	/// <summary>Whether an animated image starts playing when it is loaded.</summary>
	public bool AutoPlay
	{
		get => (bool)GetValue(AutoPlayProperty);
		set => SetValue(AutoPlayProperty, value);
	}

	/// <summary>Whether the loaded image has more than one frame.</summary>
	public bool IsAnimatedBitmap => _frames != null && _frames.Count > 1;

	public bool IsPlaying => _timer != null && _timer.IsEnabled;

	public void Play()
	{
		if (!IsAnimatedBitmap || IsPlaying)
			return;
		_timer ??= new DispatcherTimer();
		_timer.Tick -= OnTick;
		_timer.Tick += OnTick;
		_timer.Interval = TimeSpan.FromMilliseconds(_delays![_frame]);
		_timer.Start();
	}

	/// <summary>Stops on the current frame.</summary>
	public void Stop() => _timer?.Stop();

	void OnTick(object? sender, EventArgs e)
	{
		_frame = (_frame + 1) % _frames!.Count;
		_peer = _frames[_frame];
		_timer!.Interval = TimeSpan.FromMilliseconds(_delays![_frame]);
		RaisePeerSourceChanged();
	}

	void ResetAnimation()
	{
		_timer?.Stop();
		_frames = null;
		_delays = null;
		_frame = 0;
	}

	void DetectAnimation(string path)
	{
		byte[] data;
		try
		{
			data = File.ReadAllBytes(path);
		}
		catch (IOException)
		{
			return;
		}
		if (data.Length < 13 || data[0] != 'G' || data[1] != 'I' || data[2] != 'F')
			return;
		try
		{
			var decoder = new WpfImaging.GifBitmapDecoder(
				new Uri(path), WpfImaging.BitmapCreateOptions.None, WpfImaging.BitmapCacheOption.OnLoad);
			if (decoder.Frames.Count < 2)
				return;
			var frames = new List<WpfMedia.ImageSource>();
			foreach (var frame in decoder.Frames)
				frames.Add(frame);
			var delays = FrameDelays(data);
			while (delays.Count < frames.Count)
				delays.Add(100);
			_frames = frames;
			_delays = delays;
			_peer = frames[0];
		}
		catch (Exception e) when (e is IOException or NotSupportedException or ArgumentException
			or InvalidOperationException)
		{
			return;
		}
		if (AutoPlay)
			Play();
	}

	/// <summary>The delay of each frame in milliseconds, read from the graphic control extensions.</summary>
	internal static List<int> FrameDelays(byte[] data)
	{
		var delays = new List<int>();
		for (int i = 13; i + 7 < data.Length; i++)
		{
			if (data[i] == 0x21 && data[i + 1] == 0xF9 && data[i + 2] == 0x04)
			{
				int centis = data[i + 4] | (data[i + 5] << 8);
				delays.Add(centis <= 1 ? 100 : centis * 10);
				i += 7;
			}
		}
		return delays;
	}
}
