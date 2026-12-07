using System;
using System.Collections.Generic;
using System.IO;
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
		if (_timer == null)
		{
			// The GLib main loop roots a running timer: it holds the image weakly so that a page that is gone can
			// be collected, and the timer stops itself once the image is.
			var weak = new WeakReference<BitmapImage>(this);
			var timer = new DispatcherTimer();
			timer.Tick += (s, e) =>
			{
				if (weak.TryGetTarget(out var image))
					image.OnTick(s, e);
				else
					timer.Stop();
			};
			_timer = timer;
		}
		_timer.Interval = TimeSpan.FromMilliseconds(_delays![_frame]);
		_timer.Start();
		NotifyAnimationState();
	}

	/// <summary>Stops on the current frame.</summary>
	public void Stop()
	{
		_timer?.Stop();
		NotifyAnimationState();
	}

	void OnTick(object? sender, object? e)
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
		NotifyAnimationState();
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
			NotifyAnimationState();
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
		if (data.Length < 13)
			return delays;
		int i = 13;
		if ((data[10] & 0x80) != 0)
			i += 3 * (1 << ((data[10] & 7) + 1));
		int pending = -1;
		while (i < data.Length)
		{
			byte block = data[i++];
			if (block == 0x21 && i + 1 < data.Length)
			{
				byte label = data[i++];
				if (label == 0xF9 && i + 4 < data.Length && data[i] == 4)
				{
					int centis = data[i + 2] | (data[i + 3] << 8);
					pending = centis <= 1 ? 100 : centis * 10;
				}
				i = SkipSubBlocks(data, i);
			}
			else if (block == 0x2C && i + 9 <= data.Length)
			{
				byte packed = data[i + 8];
				i += 9;
				if ((packed & 0x80) != 0)
					i += 3 * (1 << ((packed & 7) + 1));
				i++;
				i = SkipSubBlocks(data, i);
				delays.Add(pending >= 0 ? pending : 100);
				pending = -1;
			}
			else
			{
				break;
			}
		}
		return delays;
	}

	static int SkipSubBlocks(byte[] data, int i)
	{
		while (i < data.Length && data[i] != 0)
			i += data[i] + 1;
		return i + 1;
	}
}
