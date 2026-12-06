using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using global::Windows.Foundation;

namespace Microsoft.Windows.AppNotifications;

/// <summary>What shows notifications on this system; <see cref="AppNotificationManager"/> drives one.</summary>
interface IAppNotificationBackend
{
	AppNotificationSetting Setting { get; }

	/// <summary>Tells the backend where clicks go: the argument string and the user input of the notification.</summary>
	void Attach(Action<string, IDictionary<string, string>> invoked);

	void Register(string displayName, Uri? iconUri);

	void Unregister();

	void Show(AppNotification notification);

	/// <summary>The progress of an already shown notification changed.</summary>
	void Update(AppNotification notification);

	void Withdraw(AppNotification notification);
}

/// <summary>
/// Shows app notifications through a backend. GTK has one only where GLib's <c>GNotification</c> reaches a desktop (Linux
/// and macOS); where none exists <see cref="IsSupported"/> is false, <see cref="Setting"/> is
/// <see cref="AppNotificationSetting.Unsupported"/>, <see cref="Show"/> shows nothing, <see cref="GetAllAsync"/> is empty and
/// <see cref="UpdateAsync(AppNotificationProgressData, string)"/> answers <see cref="AppNotificationProgressResult.Unsupported"/>.
/// </summary>
public sealed class AppNotificationManager
{
	static readonly object _gate = new object();
	static IAppNotificationBackend? _backend;
	static bool _backendResolved;

	readonly List<AppNotification> _shown = new List<AppNotification>();
	uint _nextId;
	bool _attached;

	AppNotificationManager()
	{
	}

	public static AppNotificationManager Default { get; } = new AppNotificationManager();

	/// <summary>Replaces the backend (null: none); tests use it to see what would be shown.</summary>
	internal static IAppNotificationBackend? Backend
	{
		get
		{
			lock (_gate)
			{
				if (!_backendResolved)
				{
					_backend = CreateDefaultBackend();
					_backendResolved = true;
				}
				return _backend;
			}
		}
		set
		{
			lock (_gate)
			{
				_backend = value;
				_backendResolved = true;
				Default._attached = false;
				Default._shown.Clear();
			}
		}
	}

	public AppNotificationSetting Setting => Backend?.Setting ?? AppNotificationSetting.Unsupported;

	public event TypedEventHandler<AppNotificationManager, AppNotificationActivatedEventArgs>? NotificationInvoked;

	public static bool IsSupported() => Backend != null && Backend.Setting != AppNotificationSetting.Unsupported;

	public void Register() => Register(string.Empty, null!);

	public void Register(string displayName, Uri iconUri)
	{
		var backend = Attached();
		backend?.Register(displayName, iconUri);
	}

	public void Unregister() => Backend?.Unregister();

	public void UnregisterAll()
	{
		lock (_gate)
			_shown.Clear();
		Backend?.Unregister();
	}

	public void Show(AppNotification notification)
	{
		if (notification == null)
			throw new ArgumentNullException(nameof(notification));
		var backend = Attached();
		if (backend == null)
			return;
		AppNotification? replaced = null;
		lock (_gate)
		{
			notification.Id = ++_nextId;
			if (notification.Tag.Length > 0)
			{
				replaced = _shown.FirstOrDefault(n => n.Tag == notification.Tag && n.Group == notification.Group);
				if (replaced != null)
					_shown.Remove(replaced);
			}
			_shown.Add(notification);
		}
		if (replaced != null)
			backend.Withdraw(replaced);
		backend.Show(notification);
	}

	public IAsyncOperation<AppNotificationProgressResult> UpdateAsync(AppNotificationProgressData data, string tag) =>
		UpdateAsync(data, tag, string.Empty);

	public IAsyncOperation<AppNotificationProgressResult> UpdateAsync(
		AppNotificationProgressData data, string tag, string group)
	{
		if (data == null)
			throw new ArgumentNullException(nameof(data));
		var backend = Backend;
		return Sync(() =>
		{
			if (backend == null)
				return AppNotificationProgressResult.Unsupported;
			AppNotification? target;
			lock (_gate)
				target = _shown.FirstOrDefault(n => n.Tag == tag && n.Group == group);
			if (target == null)
				return AppNotificationProgressResult.AppNotificationNotFound;
			if (target.Progress != null && data.SequenceNumber < target.Progress.SequenceNumber)
				return AppNotificationProgressResult.Succeeded;
			target.Progress = data;
			backend.Update(target);
			return AppNotificationProgressResult.Succeeded;
		});
	}

	public IAsyncAction RemoveByIdAsync(uint notificationId) => Remove(n => n.Id == notificationId);

	public IAsyncAction RemoveByTagAsync(string tag) => Remove(n => n.Tag == tag);

	public IAsyncAction RemoveByTagAndGroupAsync(string tag, string group) =>
		Remove(n => n.Tag == tag && n.Group == group);

	public IAsyncAction RemoveByGroupAsync(string group) => Remove(n => n.Group == group);

	public IAsyncAction RemoveAllAsync() => Remove(n => true);

	public IAsyncOperation<IList<AppNotification>> GetAllAsync() => Async.Run<IList<AppNotification>>(() =>
	{
		lock (_gate)
			return _shown.ToList();
	});

	/// <summary>Forgets the backend and the shown notifications, so the next use looks the default up again.</summary>
	internal static void Reset()
	{
		lock (_gate)
		{
			_backend = null;
			_backendResolved = false;
			Default._attached = false;
			Default._shown.Clear();
		}
	}

	IAppNotificationBackend? Attached()
	{
		var backend = Backend;
		if (backend != null && !_attached)
		{
			_attached = true;
			backend.Attach(Invoked);
		}
		return backend;
	}

	void Invoked(string argument, IDictionary<string, string> userInput) =>
		NotificationInvoked?.Invoke(this, new AppNotificationActivatedEventArgs(
			argument, NotificationArguments.Decode(argument), userInput));

	// GApplication is not thread-safe: the work runs on the calling thread and the result is already complete.
	static IAsyncOperation<T> Sync<T>(Func<T> work) => Async.FromTask(global::System.Threading.Tasks.Task.FromResult(work()));

	static IAsyncAction Sync(Action work)
	{
		work();
		return Async.FromTask(global::System.Threading.Tasks.Task.CompletedTask);
	}

	IAsyncAction Remove(Func<AppNotification, bool> match)
	{
		var backend = Backend;
		return Sync(() =>
		{
			List<AppNotification> removed;
			lock (_gate)
			{
				removed = _shown.Where(match).ToList();
				foreach (var n in removed)
					_shown.Remove(n);
			}
			foreach (var n in removed)
				backend?.Withdraw(n);
		});
	}

	// The GTK backend lives in Gtk4.WinUI.Xaml; this assembly cannot reference it.
	static IAppNotificationBackend? CreateDefaultBackend()
	{
		var type = Type.GetType("Gtk4.WinUI.Platform.GLibNotificationBackend, Gtk4.WinUI.Xaml", false);
		var create = type?.GetMethod("CreateDefault", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
		return create?.Invoke(null, null) as IAppNotificationBackend;
	}
}
