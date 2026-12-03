using System;
using System.Threading;
using System.Threading.Tasks;

namespace Windows.Foundation;

/// <summary>Shared state of the task-backed <see cref="IAsyncInfo"/> implementations.</summary>
abstract class TaskAsyncInfo : IAsyncInfo
{
	static int _nextId;

	readonly CancellationTokenSource? _cts;
	readonly object _gate = new object();
	bool _closed;
	bool _fired;
	bool _handlerSet;

	protected TaskAsyncInfo(Task task, CancellationTokenSource? cts)
	{
		Task = task;
		_cts = cts;
		Id = (uint)Interlocked.Increment(ref _nextId);
		task.ContinueWith(_ => Complete(), TaskContinuationOptions.ExecuteSynchronously);
	}

	public Task Task { get; }

	public uint Id { get; }

	public AsyncStatus Status =>
		!Task.IsCompleted ? AsyncStatus.Started
		: Task.IsCanceled ? AsyncStatus.Canceled
		: Task.IsFaulted ? AsyncStatus.Error
		: AsyncStatus.Completed;

	public Exception ErrorCode =>
		Task.IsFaulted ? Unwrap(Task.Exception!) : null!;

	public void Cancel() => _cts?.Cancel();

	public void Close() => _closed = true;

	protected abstract void Invoke(AsyncStatus status);

	/// <summary>Registers the completion handler; a handler set after completion runs at once.</summary>
	protected void SetHandler()
	{
		bool fireNow;
		lock (_gate)
		{
			if (_handlerSet)
				throw new InvalidOperationException("A completion handler has already been set.");
			_handlerSet = true;
			fireNow = Task.IsCompleted && !_fired;
			if (fireNow)
				_fired = true;
		}
		if (fireNow)
			Invoke(Status);
	}

	protected void EnsureNotClosed()
	{
		if (_closed)
			throw new InvalidOperationException("The asynchronous operation is closed.");
	}

	protected void RequireCompleted()
	{
		EnsureNotClosed();
		if (!Task.IsCompleted)
			throw new InvalidOperationException("The asynchronous operation has not completed.");
	}

	internal static Exception Unwrap(AggregateException e) =>
		e.InnerExceptions.Count == 1 ? e.InnerExceptions[0] : e;

	void Complete()
	{
		lock (_gate)
		{
			if (!_handlerSet || _fired)
				return;
			_fired = true;
		}
		Invoke(Status);
	}
}

sealed class TaskAsyncAction : TaskAsyncInfo, IAsyncAction
{
	AsyncActionCompletedHandler? _completed;

	public TaskAsyncAction(Task task, CancellationTokenSource? cts = null)
		: base(task, cts)
	{
	}

	public AsyncActionCompletedHandler Completed
	{
		get => _completed!;
		set
		{
			_completed = value;
			SetHandler();
		}
	}

	public void GetResults()
	{
		RequireCompleted();
		if (Task.IsCanceled)
			throw new OperationCanceledException();
		Task.GetAwaiter().GetResult();
	}

	protected override void Invoke(AsyncStatus status) => _completed?.Invoke(this, status);
}

sealed class TaskAsyncOperation<TResult> : TaskAsyncInfo, IAsyncOperation<TResult>
{
	readonly Task<TResult> _task;
	AsyncOperationCompletedHandler<TResult>? _completed;

	public TaskAsyncOperation(Task<TResult> task, CancellationTokenSource? cts = null)
		: base(task, cts)
	{
		_task = task;
	}

	public AsyncOperationCompletedHandler<TResult> Completed
	{
		get => _completed!;
		set
		{
			_completed = value;
			SetHandler();
		}
	}

	public TResult GetResults()
	{
		RequireCompleted();
		if (_task.IsCanceled)
			throw new OperationCanceledException();
		return _task.GetAwaiter().GetResult();
	}

	protected override void Invoke(AsyncStatus status) => _completed?.Invoke(this, status);
}

/// <summary>Runs work on the thread pool and exposes it in the WinRT asynchronous shapes.</summary>
static class Async
{
	public static IAsyncAction Run(Action work)
	{
		var cts = new CancellationTokenSource();
		return new TaskAsyncAction(Task.Run(work, cts.Token), cts);
	}

	public static IAsyncOperation<T> Run<T>(Func<T> work)
	{
		var cts = new CancellationTokenSource();
		return new TaskAsyncOperation<T>(Task.Run(work, cts.Token), cts);
	}

	public static IAsyncOperation<T> FromTask<T>(Task<T> task) => new TaskAsyncOperation<T>(task);

	public static IAsyncAction FromTask(Task task) => new TaskAsyncAction(task);
}
