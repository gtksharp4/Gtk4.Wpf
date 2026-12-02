using System;
using Windows.Graphics;
using Wpf = System.Windows;

namespace Microsoft.UI.Windowing;

public sealed class AppWindow
{
	readonly Wpf.Window _peer;

	internal AppWindow(Wpf.Window peer)
	{
		_peer = peer;
	}

	public string Title
	{
		get => _peer.Title;
		set => _peer.Title = value ?? string.Empty;
	}

	public SizeInt32 Size => new SizeInt32(
		(int)Math.Round(_peer.ActualWidth > 0 ? _peer.ActualWidth : _peer.Width),
		(int)Math.Round(_peer.ActualHeight > 0 ? _peer.ActualHeight : _peer.Height));

	/// <summary>GTK 4 gives a client no window position, so this is always the origin.</summary>
	public PointInt32 Position => new PointInt32(0, 0);

	public bool IsVisible => _peer.IsVisible;

	public void Resize(SizeInt32 size)
	{
		_peer.Width = size.Width;
		_peer.Height = size.Height;
	}

	/// <summary>Accepted and ignored: GTK 4 does not let a client position its window.</summary>
	public void Move(PointInt32 position)
	{
	}

	/// <summary>Sets the window icon from a file; a file the image loader cannot read is ignored.</summary>
	public void SetIcon(string iconPath)
	{
		if (iconPath == null) throw new ArgumentNullException(nameof(iconPath));
		try
		{
			string full = System.IO.Path.IsPathRooted(iconPath)
				? iconPath
				: System.IO.Path.Combine(AppContext.BaseDirectory, iconPath);
			if (System.IO.File.Exists(full))
				_peer.Icon = new Wpf.Media.Imaging.BitmapImage(new Uri(full));
		}
		catch (Exception)
		{
			// No loader for the format: the window keeps the default icon.
		}
	}

	public void Show() => Show(true);

	public void Show(bool activateWindow)
	{
		_peer.Show();
		if (activateWindow)
			_peer.Activate();
	}

	public void Hide() => _peer.Hide();
}
