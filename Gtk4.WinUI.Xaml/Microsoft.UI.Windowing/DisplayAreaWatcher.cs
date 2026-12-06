using System;
using System.Collections.Generic;
using System.Linq;
using global::Windows.Foundation;

namespace Microsoft.UI.Windowing;

public enum DisplayAreaWatcherStatus
{
	Created = 0,
	Started = 1,
	EnumerationCompleted = 2,
	Stopping = 3,
	Stopped = 4,
	Aborted = 5,
}

public sealed partial class DisplayArea
{
	/// <summary>Creates a watcher that reports the displays and their changes once it is started.</summary>
	public static DisplayAreaWatcher CreateWatcher() => new DisplayAreaWatcher();

	internal static DisplayArea FromInfo(MonitorInfo info) => new DisplayArea(info);

	internal MonitorInfo Info => _info;
}

/// <summary>
/// Reports the displays that exist when it starts (<see cref="Added"/> for each, then
/// <see cref="EnumerationCompleted"/>) and then every display that is plugged, unplugged or changes bounds or its
/// primary flag. The changes are found from the monitor list of the default GDK display (its items-changed and
/// each monitor's invalidate signal), on the GTK thread. The events are raised synchronously on the thread that
/// calls <see cref="Start"/> or <see cref="Stop"/>, or on the GTK thread for a change; WinUI raises them on
/// a background thread.
/// </summary>
public sealed class DisplayAreaWatcher
{
	readonly object _gate = new object();
	Dictionary<ulong, MonitorInfo> _known = new Dictionary<ulong, MonitorInfo>();
	readonly List<Action> _unsubscribe = new List<Action>();
	DisplayAreaWatcherStatus _status = DisplayAreaWatcherStatus.Created;

	internal DisplayAreaWatcher()
	{
	}

	public DisplayAreaWatcherStatus Status
	{
		get
		{
			lock (_gate)
				return _status;
		}
	}

	public event TypedEventHandler<DisplayAreaWatcher, DisplayArea>? Added;

	public event TypedEventHandler<DisplayAreaWatcher, DisplayArea>? Removed;

	public event TypedEventHandler<DisplayAreaWatcher, DisplayArea>? Updated;

	public event TypedEventHandler<DisplayAreaWatcher, object>? EnumerationCompleted;

	public event TypedEventHandler<DisplayAreaWatcher, object>? Stopped;

	/// <exception cref="InvalidOperationException">The watcher is running; a stopped watcher may be started again.</exception>
	public void Start()
	{
		lock (_gate)
		{
			if (_status != DisplayAreaWatcherStatus.Created && _status != DisplayAreaWatcherStatus.Stopped
				&& _status != DisplayAreaWatcherStatus.Aborted)
				throw new InvalidOperationException("The watcher is already started.");
			_status = DisplayAreaWatcherStatus.Started;
			_known = new Dictionary<ulong, MonitorInfo>();
		}
		Subscribe();
		var initial = DisplayArea.Source.Monitors();
		foreach (var info in initial)
		{
			lock (_gate)
				_known[info.Id] = info;
			Added?.Invoke(this, DisplayArea.FromInfo(info));
		}
		lock (_gate)
		{
			if (_status != DisplayAreaWatcherStatus.Started)
				return;
			_status = DisplayAreaWatcherStatus.EnumerationCompleted;
		}
		EnumerationCompleted?.Invoke(this, null!);
	}

	/// <exception cref="InvalidOperationException">The watcher is not running.</exception>
	public void Stop()
	{
		lock (_gate)
		{
			if (_status != DisplayAreaWatcherStatus.Started && _status != DisplayAreaWatcherStatus.EnumerationCompleted)
				throw new InvalidOperationException("The watcher is not running.");
			_status = DisplayAreaWatcherStatus.Stopping;
		}
		Unsubscribe();
		lock (_gate)
			_status = DisplayAreaWatcherStatus.Stopped;
		Stopped?.Invoke(this, null!);
	}

	/// <summary>Compares the monitor list with what was reported and raises the differences.</summary>
	internal void Refresh()
	{
		List<MonitorInfo> now = DisplayArea.Source.Monitors().ToList();
		var events = new List<Action>();
		lock (_gate)
		{
			if (_status != DisplayAreaWatcherStatus.EnumerationCompleted && _status != DisplayAreaWatcherStatus.Started)
				return;
			var ids = new HashSet<ulong>(now.Select(m => m.Id));
			foreach (var gone in _known.Values.Where(k => !ids.Contains(k.Id)).ToList())
			{
				_known.Remove(gone.Id);
				events.Add(() => Removed?.Invoke(this, DisplayArea.FromInfo(gone)));
			}
			foreach (var info in now)
			{
				if (!_known.TryGetValue(info.Id, out var before))
				{
					_known[info.Id] = info;
					events.Add(() => Added?.Invoke(this, DisplayArea.FromInfo(info)));
				}
				else if (!before.Bounds.Equals(info.Bounds) || before.IsPrimary != info.IsPrimary)
				{
					_known[info.Id] = info;
					events.Add(() => Updated?.Invoke(this, DisplayArea.FromInfo(info)));
				}
			}
		}
		foreach (var raise in events)
			raise();
		if (events.Count > 0 && DisplayArea.Source is GdkMonitorSource)
		{
			Unsubscribe();
			Subscribe();
		}
	}

	void Subscribe()
	{
		if (DisplayArea.Source is not GdkMonitorSource)
			return;
		try
		{
			var list = Gdk.Display.Default?.Monitors;
			if (list == null)
				return;
			void OnItems(object? o, EventArgs a) => Refresh();
			list.ItemsChanged += OnItems;
			_unsubscribe.Add(() => list.ItemsChanged -= OnItems);
			for (uint i = 0; i < list.NItems; i++)
			{
				if (list.GetObject(i) is not Gdk.Monitor monitor)
					continue;
				var m = monitor;
				void OnInvalidate(object? o, EventArgs a) => Refresh();
				m.Invalidate += OnInvalidate;
				_unsubscribe.Add(() => m.Invalidate -= OnInvalidate);
			}
		}
		catch (Exception)
		{
			// No GTK runtime or display: nothing can change.
		}
	}

	void Unsubscribe()
	{
		foreach (var undo in _unsubscribe)
			undo();
		_unsubscribe.Clear();
	}
}
