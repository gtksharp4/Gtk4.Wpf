using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Shared fixtures of the per-control behaviour suites: synthetic routing, states, binding sources.</summary>
static class Behaviour
{
	static readonly System.Windows.Point Origin = new System.Windows.Point(3, 3);

	public sealed class Model : INotifyPropertyChanged
	{
		bool? _flag = false;
		string _text = "start";
		double _level = 10;
		bool _on;
		object? _selected;
		int _index = -1;
		string _password = "";

		public event PropertyChangedEventHandler? PropertyChanged;

		public bool? Flag { get => _flag; set => Set(ref _flag, value, nameof(Flag)); }

		public string Text { get => _text; set => Set(ref _text, value, nameof(Text)); }

		public double Level { get => _level; set => Set(ref _level, value, nameof(Level)); }

		public bool On { get => _on; set => Set(ref _on, value, nameof(On)); }

		public object? Selected { get => _selected; set => Set(ref _selected, value, nameof(Selected)); }

		public int Index { get => _index; set => Set(ref _index, value, nameof(Index)); }

		public string Password { get => _password; set => Set(ref _password, value, nameof(Password)); }

		void Set<T>(ref T field, T value, string name)
		{
			field = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
		}
	}

	public sealed class CountingCommand : ICommand
	{
		public int Executed { get; private set; }

		public object? Parameter { get; private set; }

		public bool Allowed { get; set; } = true;

		public event EventHandler? CanExecuteChanged;

		public bool CanExecute(object? parameter) => Allowed;

		public void Execute(object? parameter)
		{
			Executed++;
			Parameter = parameter;
		}

		public void Changed() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
	}

	public static Binding TwoWay(object source, string path, UpdateSourceTrigger trigger = UpdateSourceTrigger.Default) =>
		new Binding { Source = source, Path = new PropertyPath(path), Mode = BindingMode.TwoWay, UpdateSourceTrigger = trigger };

	public static StackPanel Host(ElementTheme theme, params UIElement[] children)
	{
		var host = new StackPanel { RequestedTheme = theme };
		foreach (var child in children)
			host.Children.Add(child);
		return host;
	}

	public static StackPanel Host(params UIElement[] children) => Host(ElementTheme.Light, children);

	public static FrameworkElement Part(Control control, string name) =>
		(FrameworkElement)control.TemplateRoot!.FindName(name);

	public static string Current(Control control, string group) =>
		VisualStateManager.GetVisualStateGroups(control.TemplateRoot!).Single(g => g.Name == group).CurrentState?.Name ?? "";

	public static void Enter(UIElement c) => c.Peer.SimulateMouseEnterForTest();

	public static void Leave(UIElement c) => c.Peer.SimulateMouseLeaveForTest();

	public static void Press(UIElement c) => c.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, Origin, 1, true);

	public static void Release(UIElement c) => c.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, Origin, 1, false);

	/// <summary>
	/// A click as GTK delivers it: the native "clicked" reaches the engine button, but an insensitive widget never emits
	/// it. (Widget.Activate only clicks after a 250 ms timer, so the engine entry point is called directly.)
	/// </summary>
	public static void Click(UIElement c)
	{
		if (c.Peer.Widget.Sensitive)
			((System.Windows.Controls.Primitives.ButtonBase)c.Peer).AutomationClick();
	}

	public static void Key(UIElement c, WpfInput.Key key) => c.Peer.RaiseKeyDownForTest(key);

	public static Windows.UI.Color Resource(string key, ElementTheme theme)
	{
		Assert.True(FluentResources.TryGet(key, theme, out var brush), key);
		return ((Microsoft.UI.Xaml.Media.SolidColorBrush)brush).Color;
	}

	/// <summary>The colour of an engine brush (what the theme pushes into native peers).</summary>
	public static Windows.UI.Color PeerColor(System.Windows.Media.Brush? brush)
	{
		var c = ((System.Windows.Media.SolidColorBrush)brush!).Color;
		return Windows.UI.Color.FromArgb(c.A, c.R, c.G, c.B);
	}

	public static Windows.UI.Color ColorOf(Microsoft.UI.Xaml.Media.Brush? brush) =>
		((Microsoft.UI.Xaml.Media.SolidColorBrush)brush!).Color;
}
