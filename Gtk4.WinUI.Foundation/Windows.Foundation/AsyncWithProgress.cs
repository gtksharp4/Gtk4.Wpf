using System;
using System.Threading;
using System.Threading.Tasks;

namespace Windows.Foundation;

public delegate void AsyncOperationProgressHandler<TResult, TProgress>(
	IAsyncOperationWithProgress<TResult, TProgress> asyncInfo, TProgress progressInfo);

public delegate void AsyncOperationWithProgressCompletedHandler<TResult, TProgress>(
	IAsyncOperationWithProgress<TResult, TProgress> asyncInfo, AsyncStatus asyncStatus);

public interface IAsyncOperationWithProgress<TResult, TProgress> : IAsyncInfo
{
	AsyncOperationProgressHandler<TResult, TProgress> Progress { get; set; }

	AsyncOperationWithProgressCompletedHandler<TResult, TProgress> Completed { get; set; }

	TResult GetResults();
}

sealed class TaskAsyncOperationWithProgress<TResult, TProgress> : TaskAsyncInfo,
	IAsyncOperationWithProgress<TResult, TProgress>
{
	readonly Task<TResult> _task;
	AsyncOperationWithProgressCompletedHandler<TResult, TProgress>? _completed;

	public TaskAsyncOperationWithProgress(Task<TResult> task, CancellationTokenSource? cts = null)
		: base(task, cts)
	{
		_task = task;
	}

	public AsyncOperationProgressHandler<TResult, TProgress> Progress { get; set; } = null!;

	public AsyncOperationWithProgressCompletedHandler<TResult, TProgress> Completed
	{
		get => _completed!;
		set
		{
			_completed = value;
			SetHandler();
		}
	}

	internal Task<TResult> TaskOfResult => _task;

	public TResult GetResults()
	{
		RequireCompleted();
		if (_task.IsCanceled)
			throw new OperationCanceledException();
		return _task.GetAwaiter().GetResult();
	}

	/// <summary>Reports progress to the handler, if one is set.</summary>
	public void Report(TProgress progress) => Progress?.Invoke(this, progress);

	protected override void Invoke(AsyncStatus status) => _completed?.Invoke(this, status);
}

static class AsyncWithProgress
{
	/// <summary>An operation that runs <paramref name="work"/>, which reports its progress through the callback.</summary>
	public static IAsyncOperationWithProgress<T, TProgress> Run<T, TProgress>(
		Func<Action<TProgress>, T> work)
	{
		var cts = new CancellationTokenSource();
		TaskAsyncOperationWithProgress<T, TProgress>? operation = null;
		var gate = new ManualResetEventSlim(false);
		var task = Task.Run(() =>
		{
			gate.Wait();
			return work(progress => operation!.Report(progress));
		}, cts.Token);
		operation = new TaskAsyncOperationWithProgress<T, TProgress>(task, cts);
		gate.Set();
		return operation;
	}
}
