using System;

namespace Windows.Foundation;

public enum AsyncStatus
{
	Started = 0,
	Completed = 1,
	Canceled = 2,
	Error = 3,
}

public interface IAsyncInfo
{
	Exception ErrorCode { get; }

	uint Id { get; }

	AsyncStatus Status { get; }

	void Cancel();

	void Close();
}

public delegate void AsyncActionCompletedHandler(IAsyncAction asyncInfo, AsyncStatus asyncStatus);

public delegate void AsyncOperationCompletedHandler<TResult>(
	IAsyncOperation<TResult> asyncInfo, AsyncStatus asyncStatus);

public interface IAsyncAction : IAsyncInfo
{
	AsyncActionCompletedHandler Completed { get; set; }

	void GetResults();
}

public interface IAsyncOperation<TResult> : IAsyncInfo
{
	AsyncOperationCompletedHandler<TResult> Completed { get; set; }

	TResult GetResults();
}
