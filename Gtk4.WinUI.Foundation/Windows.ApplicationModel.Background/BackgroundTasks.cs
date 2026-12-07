using System;
using System.Collections.Generic;
using Gtk4.WinUI.Internal;
using global::Windows.Foundation;

namespace Windows.ApplicationModel.Background;

/// <summary>Why a background task was asked to stop.</summary>
public enum BackgroundTaskCancellationReason
{
	Abort = 0,
	Terminating = 1,
	LoggingOff = 2,
	ServicingUpdate = 3,
	IdleTask = 4,
	Uninstall = 5,
	ConditionLoss = 6,
	SystemPolicy = 7,
	QuietHoursEntered = 8,
	ExecutionTimeExceeded = 9,
	ResourceRevocation = 10,
	EnergySaver = 11,
}

/// <summary>An event that starts a background task. The layer has no background task host that evaluates triggers.</summary>
public interface IBackgroundTrigger
{
}

/// <summary>A condition that must hold for a background task to run.</summary>
public interface IBackgroundCondition
{
}

/// <summary>A background task: <see cref="Run"/> is the entry point the host calls.</summary>
public interface IBackgroundTask
{
	void Run(IBackgroundTaskInstance taskInstance);
}

public delegate void BackgroundTaskCanceledEventHandler(
	IBackgroundTaskInstance sender, BackgroundTaskCancellationReason reason);

public delegate void BackgroundTaskCompletedEventHandler(
	BackgroundTaskRegistration sender, BackgroundTaskCompletedEventArgs args);

public delegate void BackgroundTaskProgressEventHandler(
	BackgroundTaskRegistration sender, BackgroundTaskProgressEventArgs args);

/// <summary>Keeps a background task alive after its entry point returns, until <see cref="Complete"/>.</summary>
public sealed class BackgroundTaskDeferral
{
	readonly Action _completed;
	int _done;

	internal BackgroundTaskDeferral(Action completed)
	{
		_completed = completed;
	}

	/// <summary>Reports completion once; later calls do nothing.</summary>
	public void Complete()
	{
		if (global::System.Threading.Interlocked.Exchange(ref _done, 1) == 0)
			_completed();
	}
}

/// <summary>The running instance of a background task, as the task sees it.</summary>
public interface IBackgroundTaskInstance
{
	Guid InstanceId { get; }

	uint Progress { get; set; }

	uint SuspendedCount { get; }

	BackgroundTaskRegistration Task { get; }

	object TriggerDetails { get; }

	event BackgroundTaskCanceledEventHandler Canceled;

	BackgroundTaskDeferral GetDeferral();
}

public interface IBackgroundTaskRegistration
{
	string Name { get; }

	Guid TaskId { get; }

	event BackgroundTaskCompletedEventHandler Completed;

	event BackgroundTaskProgressEventHandler Progress;

	void Unregister(bool cancelTask);
}

public sealed class BackgroundTaskCompletedEventArgs
{
	internal BackgroundTaskCompletedEventArgs(Guid instanceId, Exception? error)
	{
		InstanceId = instanceId;
		Error = error;
	}

	internal Exception? Error { get; }

	public Guid InstanceId { get; }

	/// <summary>Throws the error the task ended with, if any.</summary>
	public void CheckResult()
	{
		if (Error != null)
			throw Error;
	}
}

public sealed class BackgroundTaskProgressEventArgs
{
	internal BackgroundTaskProgressEventArgs(Guid instanceId, uint progress)
	{
		InstanceId = instanceId;
		Progress = progress;
	}

	public Guid InstanceId { get; }

	public uint Progress { get; }
}

public sealed class BackgroundActivatedEventArgs
{
	internal BackgroundActivatedEventArgs(IBackgroundTaskInstance taskInstance)
	{
		TaskInstance = taskInstance;
	}

	public IBackgroundTaskInstance TaskInstance { get; }
}

/// <summary>
/// A named set of background task registrations. Registrations exist only where the system hosts background tasks,
/// which this layer does not: <see cref="AllTasks"/> is empty.
/// </summary>
public sealed class BackgroundTaskRegistrationGroup
{
	public BackgroundTaskRegistrationGroup(string id) : this(id, id)
	{
	}

	public BackgroundTaskRegistrationGroup(string id, string name)
	{
		if (string.IsNullOrEmpty(id))
			throw new ArgumentException("The id is empty.", nameof(id));
		Id = id;
		Name = name ?? id;
	}

	public string Id { get; }

	public string Name { get; }

	public IReadOnlyDictionary<Guid, BackgroundTaskRegistration> AllTasks { get; } =
		new Dictionary<Guid, BackgroundTaskRegistration>();

	public event TypedEventHandler<BackgroundTaskRegistrationGroup, BackgroundActivatedEventArgs>? BackgroundActivated;

	internal void RaiseBackgroundActivated(BackgroundActivatedEventArgs args) => BackgroundActivated?.Invoke(this, args);
}

/// <summary>
/// A registered background task. No registration can be made (<c>BackgroundTaskBuilder.Register</c> fails: there is no
/// background task host), so <see cref="AllTasks"/> and <see cref="AllTaskGroups"/> are empty and no instance of this
/// type is ever handed to an app.
/// </summary>
public sealed class BackgroundTaskRegistration : IBackgroundTaskRegistration
{
	internal BackgroundTaskRegistration(string name, Guid id, IBackgroundTrigger? trigger,
		BackgroundTaskRegistrationGroup? group)
	{
		Name = name;
		TaskId = id;
		Trigger = trigger!;
		TaskGroup = group!;
	}

	public static IReadOnlyDictionary<Guid, IBackgroundTaskRegistration> AllTasks { get; } =
		new Dictionary<Guid, IBackgroundTaskRegistration>();

	public static IReadOnlyDictionary<string, BackgroundTaskRegistrationGroup> AllTaskGroups { get; } =
		new Dictionary<string, BackgroundTaskRegistrationGroup>();

	public static BackgroundTaskRegistrationGroup GetTaskGroup(string groupId)
	{
		if (groupId == null)
			throw new ArgumentNullException(nameof(groupId));
		return null!;
	}

	public string Name { get; }

	public Guid TaskId { get; }

	public IBackgroundTrigger Trigger { get; }

	public BackgroundTaskRegistrationGroup TaskGroup { get; }

	public event BackgroundTaskCompletedEventHandler? Completed;

	public event BackgroundTaskProgressEventHandler? Progress;

	public void Unregister(bool cancelTask)
	{
	}

	internal void RaiseCompleted(BackgroundTaskCompletedEventArgs args) => Completed?.Invoke(this, args);

	internal void RaiseProgress(BackgroundTaskProgressEventArgs args) => Progress?.Invoke(this, args);
}
