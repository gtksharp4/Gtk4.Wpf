using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public partial class MediaPlayerElement
{
	readonly WpfC.Grid _stage = new WpfC.Grid();
	MediaTransportControls? _transport;

	internal static DependencyProperty TransportControlsProperty { get; } = DependencyProperty.Register(
		nameof(TransportControls), typeof(MediaTransportControls), typeof(MediaPlayerElement),
		new PropertyMetadata(null!));

	/// <summary>
	/// The transport controls, shown over the bottom of the video while <see cref="AreTransportControlsEnabled"/>. The
	/// element has default controls (created on first use) until another instance is set, for example a derived class.
	/// </summary>
	public MediaTransportControls TransportControls
	{
		get
		{
			if (GetValue(TransportControlsProperty) is MediaTransportControls controls)
				return controls;
			controls = new MediaTransportControls();
			SetValue(TransportControlsProperty, controls);
			return controls;
		}
		set => SetValue(TransportControlsProperty, value);
	}

	internal override IEnumerable<DependencyObject> LogicalChildren =>
		_transport != null ? new DependencyObject[] { _transport } : Array.Empty<DependencyObject>();

	// The controls follow the player of the element while they are enabled and show over the video.
	void UpdateTransport(DependencyProperty dp, object? value)
	{
		if (dp == TransportControlsProperty)
		{
			var old = _transport;
			_transport = (MediaTransportControls?)value;
			if (old != null && !ReferenceEquals(old, _transport))
			{
				old.Attach(null, null);
				old.SetParentCore(null);
			}
			_transport?.SetParentCore(this);
		}
		if (dp == AreTransportControlsEnabledProperty && (bool)value! && _transport == null)
			_ = TransportControls;
		// The controls need a player to show its state; the element creates its own on first use.
		if (AreTransportControlsEnabled && _transport != null)
			_ = MediaPlayer;
		Rebuild();
	}

	// The peer holds the video, with the controls over its bottom edge while they are enabled.
	void Rebuild()
	{
		_stage.Children.Clear();
		var player = _player;
		bool controlled = _transport != null && AreTransportControlsEnabled;
		var peer = (WpfC.ContentControl)Peer;
		if (player == null)
			peer.Content = null;
		else if (!controlled)
			peer.Content = player.Engine;
		else
		{
			peer.Content = null;
			_stage.Children.Add(player.Engine);
			var bar = _transport!.Peer;
			bar.VerticalAlignment = Wpf.VerticalAlignment.Bottom;
			bar.HorizontalAlignment = Wpf.HorizontalAlignment.Stretch;
			_stage.Children.Add(bar);
			peer.Content = _stage;
		}
		_transport?.Attach(controlled ? player : null, controlled ? this : null);
	}
}
