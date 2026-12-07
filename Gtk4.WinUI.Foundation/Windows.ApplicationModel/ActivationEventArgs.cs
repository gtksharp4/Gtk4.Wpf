using System;
using System.Collections.Generic;
using Windows.Foundation.Collections;
using Windows.Storage;

namespace Windows.ApplicationModel.Activation;

public interface ILaunchActivatedEventArgs : IActivatedEventArgs
{
	string Arguments { get; }

	string TileId { get; }
}

public interface IProtocolActivatedEventArgs : IActivatedEventArgs
{
	Uri Uri { get; }
}

public interface IFileActivatedEventArgs : IActivatedEventArgs
{
	IReadOnlyList<IStorageItem> Files { get; }

	string Verb { get; }
}

public interface IStartupTaskActivatedEventArgs : IActivatedEventArgs
{
	string TaskId { get; }
}

/// <summary>The arguments of an activation through a registered URI scheme.</summary>
public sealed class ProtocolActivatedEventArgs : IProtocolActivatedEventArgs
{
	internal ProtocolActivatedEventArgs(Uri uri)
		: this(uri, ApplicationExecutionState.NotRunning)
	{
	}

	internal ProtocolActivatedEventArgs(Uri uri, ApplicationExecutionState previousState)
	{
		Uri = uri ?? throw new ArgumentNullException(nameof(uri));
		PreviousExecutionState = previousState;
	}

	public Uri Uri { get; }

	/// <summary>Always empty: the launch data of a protocol activation comes from the Windows shell.</summary>
	public ValueSet Data { get; } = new ValueSet();

	/// <summary>Always empty: there is no calling package outside a packaged Windows app.</summary>
	public string CallerPackageFamilyName => string.Empty;

	public int CurrentlyShownApplicationViewId => 0;

	public ActivationKind Kind => ActivationKind.Protocol;

	public ApplicationExecutionState PreviousExecutionState { get; }
}

/// <summary>The arguments of an activation through a file type association.</summary>
public sealed class FileActivatedEventArgs : IFileActivatedEventArgs
{
	internal FileActivatedEventArgs(IReadOnlyList<IStorageItem> files, string verb)
		: this(files, verb, ApplicationExecutionState.NotRunning)
	{
	}

	internal FileActivatedEventArgs(IReadOnlyList<IStorageItem> files, string verb, ApplicationExecutionState previousState)
	{
		Files = files ?? throw new ArgumentNullException(nameof(files));
		Verb = verb ?? string.Empty;
		PreviousExecutionState = previousState;
	}

	public IReadOnlyList<IStorageItem> Files { get; }

	public string Verb { get; }

	public int CurrentlyShownApplicationViewId => 0;

	public ActivationKind Kind => ActivationKind.File;

	public ApplicationExecutionState PreviousExecutionState { get; }
}

/// <summary>The arguments of an activation by a startup task registered through the activation registration.</summary>
public sealed class StartupTaskActivatedEventArgs : IStartupTaskActivatedEventArgs
{
	internal StartupTaskActivatedEventArgs(string taskId)
	{
		TaskId = taskId ?? throw new ArgumentNullException(nameof(taskId));
	}

	public string TaskId { get; }

	public ActivationKind Kind => ActivationKind.StartupTask;

	public ApplicationExecutionState PreviousExecutionState => ApplicationExecutionState.NotRunning;
}
