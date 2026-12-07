using System;
using System.Collections.Generic;
using global::Windows.Media.Playback;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using WpfThreading = System.Windows.Threading;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The playback controls of a <see cref="MediaPlayerElement"/>: play and pause, a seek bar with the position and
/// duration, volume with a mute button, and the optional stop, skip, fast play, repeat, playback rate, track and zoom
/// buttons that the Is*ButtonVisible and Is*Enabled properties switch on. They follow the state of the
/// <see cref="MediaPlayer"/> of the element (the buttons, seek bar and volume reflect it, and a command acts on it);
/// where the GTK runtime has no media backend the player reports <c>MediaFailed</c> and the controls show the
/// source as not playable (play and seek are disabled). What the engine cannot do is not faked: it cannot change the
/// playback rate, so the fast-forward and fast-rewind buttons take the <see cref="FastPlayFallbackBehaviour"/> (Skip, the
/// default, jumps 10 seconds; Hide hides them; Disable disables them) and the playback rate button stays disabled;
/// the player has no playlist, so the previous and next track buttons stay disabled. The controls are built from
/// buttons, a slider and text, not from a ControlTemplate (a template replaces them and the player is then
/// driven through its own API); the thumbnail preview of the seek bar (ThumbnailRequested) is described in MediaTransportControls.Thumbnail.cs. With
/// <see cref="ShowAndHideAutomatically"/> (the default) the controls hide when the pointer leaves while the media
/// plays, and show when it enters or the media pauses.
/// </summary>
public partial class MediaTransportControls : Control
{
	const double SkipBackSeconds = 10;
	const double SkipForwardSeconds = 30;
	const double FastSeconds = 10;

	readonly Grid _root = new Grid();
	readonly StackPanel _buttons = new StackPanel { Orientation = Orientation.Horizontal };
	readonly Grid _seekRow = new Grid();
	readonly TextBlock _position = new TextBlock { Text = "0:00", VerticalAlignment = VerticalAlignment.Center };
	readonly TextBlock _duration = new TextBlock { Text = "0:00", VerticalAlignment = VerticalAlignment.Center };
	readonly Slider _seek = new Slider { Minimum = 0, Maximum = 0, StepFrequency = 0.001 };
	readonly Button _previous = Make("\u23EE");
	readonly Button _skipBackward = Make("\u21BA");
	readonly Button _rewind = Make("\u00AB");
	readonly Button _playPause = Make("\u25B6");
	readonly Button _stop = Make("\u25A0");
	readonly Button _forward = Make("\u00BB");
	readonly Button _skipForward = Make("\u21BB");
	readonly Button _next = Make("\u23ED");
	readonly Button _repeat = Make("\u27F3");
	readonly Button _rate = Make("1\u00D7");
	readonly Button _mute = Make("\u266B");
	readonly Slider _volume = new Slider { Minimum = 0, Maximum = 100, Value = 100, Width = 80 };
	readonly Button _zoom = Make("\u2922");
	readonly WpfThreading.DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
	MediaPlayer? _player;
	FrameworkElement? _owner;
	bool _updating;
	bool _failed;

	public MediaTransportControls()
	{
		_seekRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_seekRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		_seekRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetColumn(_seek, 1);
		_position.Margin = new Thickness(8, 0, 8, 0);
		_duration.Margin = new Thickness(8, 0, 8, 0);
		Grid.SetColumn(_duration, 2);
		_seekRow.Children.Add(_position);
		_seekRow.Children.Add(_seek);
		_seekRow.Children.Add(_duration);
		foreach (var button in new[]
		{
			_previous, _skipBackward, _rewind, _playPause, _stop, _forward, _skipForward, _next, _repeat, _rate,
			_mute,
		})
			_buttons.Children.Add(button);
		_buttons.Children.Add(_volume);
		_buttons.Children.Add(_zoom);
		_playPause.Click += (s, e) => TogglePlayback();
		_stop.Click += (s, e) => Stop();
		_skipBackward.Click += (s, e) => Seek(-SkipBackSeconds);
		_skipForward.Click += (s, e) => Seek(SkipForwardSeconds);
		_rewind.Click += (s, e) => Seek(-FastSeconds);
		_forward.Click += (s, e) => Seek(FastSeconds);
		_repeat.Click += (s, e) =>
		{
			if (_player != null)
				_player.IsLoopingEnabled = !_player.IsLoopingEnabled;
			Refresh();
		};
		_mute.Click += (s, e) =>
		{
			if (_player != null)
				_player.IsMuted = !_player.IsMuted;
		};
		_zoom.Click += (s, e) =>
		{
			if (_owner is MediaPlayerElement video)
				video.Stretch = video.Stretch == Stretch.UniformToFill ? Stretch.Uniform : Stretch.UniformToFill;
#if GTK4_UWP
			else if (_owner is MediaElement element)
				element.Stretch = element.Stretch == Stretch.UniformToFill ? Stretch.Uniform : Stretch.UniformToFill;
#endif
		};
		_seek.ValueChanged += (s, e) =>
		{
			if (!_updating && _player != null && IsSeekEnabled)
				_player.Position = TimeSpan.FromSeconds(e.NewValue);
		};
		_volume.ValueChanged += (s, e) =>
		{
			if (!_updating && _player != null && IsVolumeEnabled)
				_player.Volume = e.NewValue / 100;
		};
		_timer.Tick += (s, e) => RefreshPosition();
		HookThumbnail();
		// Without an owning element the controls follow their own pointer; with one, the element does (a hidden
		// bar has no area to enter), see OnOwnerPointerEntered.
		PointerEntered += (s, e) =>
		{
			if (_owner == null)
				OnOwnerPointerEntered(s, e);
		};
		PointerExited += (s, e) =>
		{
			if (_owner == null)
				OnOwnerPointerExited(s, e);
		};
		// The controls sit over the video: a dark translucent bar with light text.
		_root.Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(0xCC, 0x20, 0x20, 0x20));
		var light = new SolidColorBrush(global::Windows.UI.Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF));
		_position.Foreground = _duration.Foreground = light;
		foreach (var element in _buttons.Children)
			if (element is Button button)
				button.Foreground = light;
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		ApplyLayout();
		Refresh();
	}

	public static DependencyProperty FastPlayFallbackBehaviourProperty { get; } = DependencyProperty.Register(
		nameof(FastPlayFallbackBehaviour), typeof(FastPlayFallbackBehaviour), typeof(MediaTransportControls),
		new PropertyMetadata(FastPlayFallbackBehaviour.Skip));

	public static DependencyProperty IsCompactProperty { get; } = Flag(nameof(IsCompact), false);

	public static DependencyProperty IsFastForwardButtonVisibleProperty { get; } =
		Flag(nameof(IsFastForwardButtonVisible), false);

	public static DependencyProperty IsFastForwardEnabledProperty { get; } = Flag(nameof(IsFastForwardEnabled), false);

	public static DependencyProperty IsFastRewindButtonVisibleProperty { get; } =
		Flag(nameof(IsFastRewindButtonVisible), false);

	public static DependencyProperty IsFastRewindEnabledProperty { get; } = Flag(nameof(IsFastRewindEnabled), false);

	public static DependencyProperty IsNextTrackButtonVisibleProperty { get; } =
		Flag(nameof(IsNextTrackButtonVisible), false);

	public static DependencyProperty IsPlaybackRateButtonVisibleProperty { get; } =
		Flag(nameof(IsPlaybackRateButtonVisible), false);

	public static DependencyProperty IsPlaybackRateEnabledProperty { get; } =
		Flag(nameof(IsPlaybackRateEnabled), false);

	public static DependencyProperty IsPreviousTrackButtonVisibleProperty { get; } =
		Flag(nameof(IsPreviousTrackButtonVisible), false);

	public static DependencyProperty IsRepeatButtonVisibleProperty { get; } = Flag(nameof(IsRepeatButtonVisible), false);

	public static DependencyProperty IsRepeatEnabledProperty { get; } = Flag(nameof(IsRepeatEnabled), false);

	public static DependencyProperty IsSeekBarVisibleProperty { get; } = Flag(nameof(IsSeekBarVisible), true);

	public static DependencyProperty IsSeekEnabledProperty { get; } = Flag(nameof(IsSeekEnabled), true);

	public static DependencyProperty IsSkipBackwardButtonVisibleProperty { get; } =
		Flag(nameof(IsSkipBackwardButtonVisible), false);

	public static DependencyProperty IsSkipBackwardEnabledProperty { get; } = Flag(nameof(IsSkipBackwardEnabled), false);

	public static DependencyProperty IsSkipForwardButtonVisibleProperty { get; } =
		Flag(nameof(IsSkipForwardButtonVisible), false);

	public static DependencyProperty IsSkipForwardEnabledProperty { get; } = Flag(nameof(IsSkipForwardEnabled), false);

	public static DependencyProperty IsStopButtonVisibleProperty { get; } = Flag(nameof(IsStopButtonVisible), false);

	public static DependencyProperty IsStopEnabledProperty { get; } = Flag(nameof(IsStopEnabled), false);

	public static DependencyProperty IsVolumeButtonVisibleProperty { get; } = Flag(nameof(IsVolumeButtonVisible), true);

	public static DependencyProperty IsVolumeEnabledProperty { get; } = Flag(nameof(IsVolumeEnabled), true);

	public static DependencyProperty IsZoomButtonVisibleProperty { get; } = Flag(nameof(IsZoomButtonVisible), true);

	public static DependencyProperty IsZoomEnabledProperty { get; } = Flag(nameof(IsZoomEnabled), true);

	public static DependencyProperty ShowAndHideAutomaticallyProperty { get; } =
		Flag(nameof(ShowAndHideAutomatically), true);

	/// <summary>What the fast-forward and fast-rewind buttons do, as the engine cannot change the playback rate.</summary>
	public FastPlayFallbackBehaviour FastPlayFallbackBehaviour
	{
		get => (FastPlayFallbackBehaviour)GetValue(FastPlayFallbackBehaviourProperty);
		set => SetValue(FastPlayFallbackBehaviourProperty, value);
	}

	/// <summary>True shows the seek bar in the row of the buttons; false (the default) shows two rows.</summary>
	public bool IsCompact
	{
		get => Get(IsCompactProperty);
		set => SetValue(IsCompactProperty, value);
	}

	public bool IsFastForwardButtonVisible
	{
		get => Get(IsFastForwardButtonVisibleProperty);
		set => SetValue(IsFastForwardButtonVisibleProperty, value);
	}

	public bool IsFastForwardEnabled
	{
		get => Get(IsFastForwardEnabledProperty);
		set => SetValue(IsFastForwardEnabledProperty, value);
	}

	public bool IsFastRewindButtonVisible
	{
		get => Get(IsFastRewindButtonVisibleProperty);
		set => SetValue(IsFastRewindButtonVisibleProperty, value);
	}

	public bool IsFastRewindEnabled
	{
		get => Get(IsFastRewindEnabledProperty);
		set => SetValue(IsFastRewindEnabledProperty, value);
	}

	/// <summary>Shown when set; the button stays disabled, as the player has no playlist.</summary>
	public bool IsNextTrackButtonVisible
	{
		get => Get(IsNextTrackButtonVisibleProperty);
		set => SetValue(IsNextTrackButtonVisibleProperty, value);
	}

	/// <summary>Shown when set; the button stays disabled, as the engine cannot change the playback rate.</summary>
	public bool IsPlaybackRateButtonVisible
	{
		get => Get(IsPlaybackRateButtonVisibleProperty);
		set => SetValue(IsPlaybackRateButtonVisibleProperty, value);
	}

	/// <summary>Stored: the engine cannot change the playback rate, so the button stays disabled.</summary>
	public bool IsPlaybackRateEnabled
	{
		get => Get(IsPlaybackRateEnabledProperty);
		set => SetValue(IsPlaybackRateEnabledProperty, value);
	}

	/// <summary>Shown when set; the button stays disabled, as the player has no playlist.</summary>
	public bool IsPreviousTrackButtonVisible
	{
		get => Get(IsPreviousTrackButtonVisibleProperty);
		set => SetValue(IsPreviousTrackButtonVisibleProperty, value);
	}

	public bool IsRepeatButtonVisible
	{
		get => Get(IsRepeatButtonVisibleProperty);
		set => SetValue(IsRepeatButtonVisibleProperty, value);
	}

	/// <summary>Whether the repeat button toggles <c>IsLoopingEnabled</c> of the player.</summary>
	public bool IsRepeatEnabled
	{
		get => Get(IsRepeatEnabledProperty);
		set => SetValue(IsRepeatEnabledProperty, value);
	}

	public bool IsSeekBarVisible
	{
		get => Get(IsSeekBarVisibleProperty);
		set => SetValue(IsSeekBarVisibleProperty, value);
	}

	public bool IsSeekEnabled
	{
		get => Get(IsSeekEnabledProperty);
		set => SetValue(IsSeekEnabledProperty, value);
	}

	public bool IsSkipBackwardButtonVisible
	{
		get => Get(IsSkipBackwardButtonVisibleProperty);
		set => SetValue(IsSkipBackwardButtonVisibleProperty, value);
	}

	public bool IsSkipBackwardEnabled
	{
		get => Get(IsSkipBackwardEnabledProperty);
		set => SetValue(IsSkipBackwardEnabledProperty, value);
	}

	public bool IsSkipForwardButtonVisible
	{
		get => Get(IsSkipForwardButtonVisibleProperty);
		set => SetValue(IsSkipForwardButtonVisibleProperty, value);
	}

	public bool IsSkipForwardEnabled
	{
		get => Get(IsSkipForwardEnabledProperty);
		set => SetValue(IsSkipForwardEnabledProperty, value);
	}

	public bool IsStopButtonVisible
	{
		get => Get(IsStopButtonVisibleProperty);
		set => SetValue(IsStopButtonVisibleProperty, value);
	}

	public bool IsStopEnabled
	{
		get => Get(IsStopEnabledProperty);
		set => SetValue(IsStopEnabledProperty, value);
	}

	public bool IsVolumeButtonVisible
	{
		get => Get(IsVolumeButtonVisibleProperty);
		set => SetValue(IsVolumeButtonVisibleProperty, value);
	}

	public bool IsVolumeEnabled
	{
		get => Get(IsVolumeEnabledProperty);
		set => SetValue(IsVolumeEnabledProperty, value);
	}

	/// <summary>The zoom button toggles the Stretch of the element between Uniform and UniformToFill.</summary>
	public bool IsZoomButtonVisible
	{
		get => Get(IsZoomButtonVisibleProperty);
		set => SetValue(IsZoomButtonVisibleProperty, value);
	}

	public bool IsZoomEnabled
	{
		get => Get(IsZoomEnabledProperty);
		set => SetValue(IsZoomEnabledProperty, value);
	}

	public bool ShowAndHideAutomatically
	{
		get => Get(ShowAndHideAutomaticallyProperty);
		set => SetValue(ShowAndHideAutomaticallyProperty, value);
	}

	/// <summary>Shows the controls if they are hidden.</summary>
	public void Show() => _root.Visibility = Visibility.Visible;

	/// <summary>Hides the controls if they are shown.</summary>
	public void Hide() => _root.Visibility = Visibility.Collapsed;

	internal Button PlayPauseButton => _playPause;

	internal Button StopButton => _stop;

	internal Button SkipBackwardButton => _skipBackward;

	internal Button SkipForwardButton => _skipForward;

	internal Button FastForwardButton => _forward;

	internal Button FastRewindButton => _rewind;

	internal Button PreviousTrackButton => _previous;

	internal Button NextTrackButton => _next;

	internal Button RepeatButton => _repeat;

	internal Button PlaybackRateButton => _rate;

	internal Button MuteButton => _mute;

	internal Button ZoomButton => _zoom;

	internal Slider SeekSlider => _seek;

	internal Slider VolumeSlider => _volume;

	internal string PositionText => _position.Text;

	internal string DurationText => _duration.Text;

	internal bool IsShown => _root.Visibility == Visibility.Visible;

	internal Grid SeekRow => _seekRow;

	internal StackPanel ButtonRow => _buttons;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	static Button Make(string glyph) => new Button { Content = glyph, Padding = new Thickness(8, 4, 8, 4) };

	static DependencyProperty Flag(string name, bool value) => DependencyProperty.Register(
		name, typeof(bool), typeof(MediaTransportControls), new PropertyMetadata(value));

	bool Get(DependencyProperty dp) => (bool)GetValue(dp);

	/// <summary>Follows the player of the element; null detaches.</summary>
	internal void Attach(MediaPlayer? player, FrameworkElement? owner)
	{
		if (ReferenceEquals(_player, player) && ReferenceEquals(_owner, owner))
			return;
		if (_player != null)
		{
			_player.CurrentStateChanged -= OnPlayerChanged;
			_player.MediaOpened -= OnPlayerChanged;
			_player.MediaEnded -= OnPlayerChanged;
			_player.MediaFailed -= OnPlayerFailed;
			_player.SourceChanged -= OnSourceChanged;
			_player.VolumeChanged -= OnPlayerChanged;
			_player.IsMutedChanged -= OnPlayerChanged;
		}
		if (_owner != null)
		{
			_owner.PointerEntered -= OnOwnerPointerEntered;
			_owner.PointerMoved -= OnOwnerPointerEntered;
			_owner.PointerExited -= OnOwnerPointerExited;
		}
		_player = player;
		_owner = owner;
		if (owner != null)
		{
			owner.PointerEntered += OnOwnerPointerEntered;
			owner.PointerMoved += OnOwnerPointerEntered;
			owner.PointerExited += OnOwnerPointerExited;
		}
		if (player != null)
		{
			player.CurrentStateChanged += OnPlayerChanged;
			player.MediaOpened += OnPlayerChanged;
			player.MediaEnded += OnPlayerChanged;
			player.MediaFailed += OnPlayerFailed;
			player.SourceChanged += OnSourceChanged;
			player.VolumeChanged += OnPlayerChanged;
			player.IsMutedChanged += OnPlayerChanged;
		}
		Refresh();
	}

	void OnPlayerChanged(MediaPlayer sender, object args) => Refresh();

	void OnOwnerPointerEntered(object sender, PointerRoutedEventArgs e)
	{
		if (ShowAndHideAutomatically)
			Show();
	}

	void OnOwnerPointerExited(object sender, PointerRoutedEventArgs e)
	{
		if (ShowAndHideAutomatically && _player?.CurrentState == MediaPlayerState.Playing)
			Hide();
	}

	void OnSourceChanged(MediaPlayer sender, object args)
	{
		_failed = false;
		Refresh();
	}

	// A source the player could not open leaves play and the seek bar disabled until another source is set.
	void OnPlayerFailed(MediaPlayer sender, MediaPlayerFailedEventArgs args)
	{
		_failed = true;
		Refresh();
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == IsCompactProperty)
			ApplyLayout();
		if (dp == IsCompactProperty || dp == FastPlayFallbackBehaviourProperty || dp == IsEnabledProperty
			|| (dp.OwnerType == typeof(MediaTransportControls) && dp.PropertyType == typeof(bool)))
			Refresh();
	}

	void ApplyLayout()
	{
		_root.Children.Clear();
		_root.RowDefinitions.Clear();
		_root.ColumnDefinitions.Clear();
		if (IsCompact)
		{
			_root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			_root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
			Grid.SetRow(_seekRow, 0);
			Grid.SetColumn(_seekRow, 1);
			Grid.SetRow(_buttons, 0);
			Grid.SetColumn(_buttons, 0);
		}
		else
		{
			_root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			_root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			Grid.SetRow(_seekRow, 0);
			Grid.SetColumn(_seekRow, 0);
			Grid.SetRow(_buttons, 1);
			Grid.SetColumn(_buttons, 0);
		}
		_root.Children.Add(_seekRow);
		_root.Children.Add(_buttons);
	}

	static string Format(TimeSpan time)
	{
		int total = (int)Math.Max(0, time.TotalSeconds);
		return total >= 3600
			? $"{total / 3600}:{total / 60 % 60:00}:{total % 60:00}"
			: $"{total / 60}:{total % 60:00}";
	}

	static Visibility Vis(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

	void TogglePlayback()
	{
		if (_player == null || _player.Source == null)
			return;
		if (_player.CurrentState == MediaPlayerState.Playing)
			_player.Pause();
		else
			_player.Play();
	}

	void Stop()
	{
		if (_player == null || _player.Source == null)
			return;
		_player.Pause();
		_player.Position = TimeSpan.Zero;
		Refresh();
	}

	void Seek(double seconds)
	{
		if (_player == null)
			return;
		var duration = _player.NaturalDuration;
		var target = _player.Position + TimeSpan.FromSeconds(seconds);
		if (target < TimeSpan.Zero)
			target = TimeSpan.Zero;
		if (duration > TimeSpan.Zero && target > duration)
			target = duration;
		_player.Position = target;
		RefreshPosition();
	}

	void RefreshPosition()
	{
		if (_player == null)
			return;
		_updating = true;
		try
		{
			var position = _player.Position;
			_position.Text = Format(position);
			if (_seek.Maximum > 0)
				_seek.Value = Math.Min(_seek.Maximum, position.TotalSeconds);
		}
		finally
		{
			_updating = false;
		}
	}

	/// <summary>Brings every control up to date with the player and the properties.</summary>
	internal void Refresh()
	{
		var player = _player;
		bool hasSource = player?.Source != null && !_failed;
		var duration = player?.NaturalDuration ?? TimeSpan.Zero;
		bool seekable = hasSource && duration > TimeSpan.Zero;
		bool playing = player?.CurrentState == MediaPlayerState.Playing;
		bool fastShown = FastPlayFallbackBehaviour != FastPlayFallbackBehaviour.Hide;
		bool fastEnabled = FastPlayFallbackBehaviour != FastPlayFallbackBehaviour.Disable;
		_updating = true;
		try
		{
			_playPause.Content = playing ? "\u23F8" : "\u25B6";
			_playPause.IsEnabled = hasSource;
			_stop.Visibility = Vis(IsStopButtonVisible);
			_stop.IsEnabled = IsStopEnabled && hasSource;
			_skipBackward.Visibility = Vis(IsSkipBackwardButtonVisible);
			_skipBackward.IsEnabled = IsSkipBackwardEnabled && seekable;
			_skipForward.Visibility = Vis(IsSkipForwardButtonVisible);
			_skipForward.IsEnabled = IsSkipForwardEnabled && seekable;
			_rewind.Visibility = Vis(IsFastRewindButtonVisible && fastShown);
			_rewind.IsEnabled = IsFastRewindEnabled && fastEnabled && seekable;
			_forward.Visibility = Vis(IsFastForwardButtonVisible && fastShown);
			_forward.IsEnabled = IsFastForwardEnabled && fastEnabled && seekable;
			_previous.Visibility = Vis(IsPreviousTrackButtonVisible);
			_previous.IsEnabled = false;
			_next.Visibility = Vis(IsNextTrackButtonVisible);
			_next.IsEnabled = false;
			_rate.Visibility = Vis(IsPlaybackRateButtonVisible);
			_rate.IsEnabled = false;
			_repeat.Visibility = Vis(IsRepeatButtonVisible);
			_repeat.IsEnabled = IsRepeatEnabled && player != null;
			_repeat.Opacity = player?.IsLoopingEnabled == true ? 1 : 0.6;
			_mute.Visibility = Vis(IsVolumeButtonVisible);
			_mute.Content = player?.IsMuted == true ? "\u2715" : "\u266B";
			_mute.IsEnabled = IsVolumeEnabled && player != null;
			_volume.Visibility = Vis(IsVolumeButtonVisible);
			_volume.IsEnabled = IsVolumeEnabled && player != null;
			_volume.Value = (player?.Volume ?? 1) * 100;
			_zoom.Visibility = Vis(IsZoomButtonVisible);
			_zoom.IsEnabled = IsZoomEnabled && _owner != null;
			_seekRow.Visibility = Vis(IsSeekBarVisible);
			_seek.Maximum = Math.Max(0, duration.TotalSeconds);
			_seek.IsEnabled = IsSeekEnabled && seekable;
			_duration.Text = Format(duration);
			_position.Text = Format(player?.Position ?? TimeSpan.Zero);
			_seek.Value = player == null ? 0 : Math.Min(_seek.Maximum, player.Position.TotalSeconds);
			_position.Visibility = _duration.Visibility = Vis(!IsCompact);
		}
		finally
		{
			_updating = false;
		}
		if (playing && !_timer.IsEnabled)
			_timer.Start();
		else if (!playing && _timer.IsEnabled)
			_timer.Stop();
		// A paused or stopped player shows its controls; a playing one hides them unless the pointer is over.
		if (ShowAndHideAutomatically && !playing)
			Show();
	}
}

