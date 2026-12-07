using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;

namespace System;

/// <summary>Await and Task interop for the WinRT asynchronous interfaces, as in the Windows SDK projection.</summary>
public static class WindowsRuntimeSystemExtensions
{
	public static Task AsTask(this IAsyncAction source, CancellationToken cancellationToken)
	{
		if (source == null) throw new ArgumentNullException(nameof(source));
		if (source is TaskAsyncAction own)
			return Link(own.Task, source, cancellationToken);
		var tcs = new TaskCompletionSource<object?>();
		source.Completed = (info, status) => Finish(tcs, info, status, () => { info.GetResults(); return null; });
		return Link(tcs.Task, source, cancellationToken);
	}

	public static Task AsTask(this IAsyncAction source) => source.AsTask(CancellationToken.None);

	public static TaskAwaiter GetAwaiter(this IAsyncAction source) => source.AsTask().GetAwaiter();

	public static void Wait(this IAsyncAction source) => source.AsTask().GetAwaiter().GetResult();

	public static Task<TResult> AsTask<TResult>(this IAsyncOperation<TResult> source, CancellationToken cancellationToken)
	{
		if (source == null) throw new ArgumentNullException(nameof(source));
		if (source is TaskAsyncOperation<TResult> own)
			return Link((Task<TResult>)own.Task, source, cancellationToken);
		var tcs = new TaskCompletionSource<TResult>();
		source.Completed = (info, status) => Finish(tcs, info, status, info.GetResults);
		return Link(tcs.Task, source, cancellationToken);
	}

	public static Task<TResult> AsTask<TResult>(this IAsyncOperation<TResult> source) =>
		source.AsTask(CancellationToken.None);

	public static TaskAwaiter<TResult> GetAwaiter<TResult>(this IAsyncOperation<TResult> source) =>
		source.AsTask().GetAwaiter();

	public static void Wait<TResult>(this IAsyncOperation<TResult> source) => source.AsTask().GetAwaiter().GetResult();

	public static TResult Get<TResult>(this IAsyncOperation<TResult> source) =>
		source.AsTask().GetAwaiter().GetResult();

	public static Task<TResult> AsTask<TResult, TProgress>(this IAsyncOperationWithProgress<TResult, TProgress> source,
		CancellationToken cancellationToken, IProgress<TProgress>? progress)
	{
		if (source == null) throw new ArgumentNullException(nameof(source));
		if (progress != null)
			source.Progress = (info, value) => progress.Report(value);
		if (source is TaskAsyncOperationWithProgress<TResult, TProgress> own)
			return Link(own.TaskOfResult, source, cancellationToken);
		var tcs = new TaskCompletionSource<TResult>();
		source.Completed = (info, status) => Finish(tcs, info, status, info.GetResults);
		return Link(tcs.Task, source, cancellationToken);
	}

	public static Task<TResult> AsTask<TResult, TProgress>(this IAsyncOperationWithProgress<TResult, TProgress> source) =>
		source.AsTask(CancellationToken.None, null);

	public static Task<TResult> AsTask<TResult, TProgress>(this IAsyncOperationWithProgress<TResult, TProgress> source,
		CancellationToken cancellationToken) => source.AsTask(cancellationToken, null);

	public static Task<TResult> AsTask<TResult, TProgress>(this IAsyncOperationWithProgress<TResult, TProgress> source,
		IProgress<TProgress> progress) => source.AsTask(CancellationToken.None, progress);

	public static TaskAwaiter<TResult> GetAwaiter<TResult, TProgress>(
		this IAsyncOperationWithProgress<TResult, TProgress> source) => source.AsTask().GetAwaiter();

	public static IAsyncAction AsAsyncAction(this Task source)
	{
		if (source == null) throw new ArgumentNullException(nameof(source));
		return global::Windows.Foundation.Async.FromTask(source);
	}

	public static IAsyncOperation<TResult> AsAsyncOperation<TResult>(this Task<TResult> source)
	{
		if (source == null) throw new ArgumentNullException(nameof(source));
		return global::Windows.Foundation.Async.FromTask(source);
	}

	static Task Link(Task task, IAsyncInfo source, CancellationToken token)
	{
		if (token.CanBeCanceled)
			token.Register(source.Cancel);
		return task;
	}

	static Task<T> Link<T>(Task<T> task, IAsyncInfo source, CancellationToken token)
	{
		if (token.CanBeCanceled)
			token.Register(source.Cancel);
		return task;
	}

	static void Finish<T>(TaskCompletionSource<T> tcs, IAsyncInfo info, AsyncStatus status, Func<T> results)
	{
		switch (status)
		{
			case AsyncStatus.Canceled:
				tcs.TrySetCanceled();
				break;
			case AsyncStatus.Error:
				tcs.TrySetException(info.ErrorCode);
				break;
			default:
				try { tcs.TrySetResult(results()); }
				catch (Exception e) { tcs.TrySetException(e); }
				break;
		}
	}
}
