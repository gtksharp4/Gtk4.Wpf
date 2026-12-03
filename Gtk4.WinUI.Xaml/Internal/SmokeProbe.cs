using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls;
using System.Windows.Threading;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The GTK4_WINUI_SMOKE diagnostic: once the first activated window is mapped and laid out it writes one line
/// describing the tree, optionally saves a snapshot (GTK4_WINUI_SMOKE_SNAPSHOT), then exits the application.
/// No window within 20 seconds writes a timeout to stderr and exits with code 3.
/// </summary>
sealed class SmokeProbe
{
	static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

	readonly Application _app;
	readonly string? _snapshot;
	readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
	DateTime _deadline;
	bool _done;

	SmokeProbe(Application app, string? snapshot)
	{
		_app = app;
		_snapshot = snapshot;
		_timer.Tick += (s, e) => Poll();
	}

	public static SmokeProbe? FromEnvironment(Application app)
	{
		if (Environment.GetEnvironmentVariable("GTK4_WINUI_SMOKE") != "1")
			return null;
		string? snapshot = Environment.GetEnvironmentVariable("GTK4_WINUI_SMOKE_SNAPSHOT");
		return new SmokeProbe(app, string.IsNullOrEmpty(snapshot) ? null : snapshot);
	}

	public void Begin()
	{
		_deadline = DateTime.UtcNow + Timeout;
		_timer.Start();
	}

	public void End() => _timer.Stop();

	void Poll()
	{
		if (_done)
			return;
		var window = _app.Windows.FirstOrDefault(w => IsReady(w));
		if (window != null)
		{
			_done = true;
			_timer.Stop();
			_app.Guard(() =>
			{
				Console.Out.WriteLine(Describe(window));
				Console.Out.Flush();
				if (_snapshot != null)
					GtkSnapshotWriter.Save(window.Peer.Widget, _snapshot);
			});
			_app.Exit();
		}
		else if (DateTime.UtcNow > _deadline)
		{
			_done = true;
			_timer.Stop();
			Console.Error.WriteLine("GTK4-WINUI-SMOKE timeout");
			Console.Error.Flush();
			Environment.ExitCode = 3;
			_app.Exit();
		}
	}

	static bool IsReady(Window window) =>
		window.Peer.IsVisible && window.Peer.Widget.IsMapped && window.Peer.ActualWidth > 0
		&& window.Peer.ActualHeight > 0;

	internal static string Describe(Window window)
	{
		var names = new List<string>();
		var texts = new List<string>();
		if (window.Content != null)
			Walk(window.Content, names, texts);
		return "GTK4-WINUI-SMOKE title=\"" + window.Title + "\" names=" + string.Join(",", names)
			+ " texts=" + string.Join("|", texts);
	}

	static void Walk(DependencyObject node, List<string> names, List<string> texts)
	{
		if (node is FrameworkElement fe && fe.Name.Length > 0)
			names.Add(fe.Name);
		if (node is TextBlock text)
			texts.Add(text.Text);
		if (node is UIElement element)
		{
			// The names inside a control template belong to the template, not to the page.
			var children = node is Controls.Control { IsTemplated: true } templated
				? templated.ContentChildren : element.LogicalChildren;
			foreach (var child in children)
				Walk(child, names, texts);
		}
	}
}
