using System;
using System.Collections.Generic;
using System.Threading;
using Windows.Foundation;

namespace Windows.System.Threading;

/// <summary>Where a work item waits in the queue: High items run before Normal ones, Normal before Low.</summary>
public enum WorkItemPriority
{
	Low = -1,
	Normal = 0,
	High = 1,
}

/// <summary>Whether a work item shares the processor with others.</summary>
[Flags]
public enum WorkItemOptions : uint
{
	None = 0,
	TimeSliced = 1,
}

/// <summary>The work of a thread pool item; <paramref name="operation"/> is the item, whose Status shows a cancellation.</summary>
public delegate void WorkItemHandler(IAsyncAction operation);

/// <summary>
/// Runs work on background threads. The pool has its own queue, so the priority is real: while every worker is busy,
/// queued High items start before Normal ones and Normal before Low ones, and items of one priority start in the
/// order they were submitted. <see cref="WorkItemOptions.TimeSliced"/> is accepted and has no effect, as the engine
/// time-slices the threads of every item.
/// </summary>
public static class ThreadPool
{
	static readonly object _gate = new object();
	static readonly Queue<WorkItem>[] _queues = { new Queue<WorkItem>(), new Queue<WorkItem>(), new Queue<WorkItem>() };
	static int _workers;
	static int _idle;
	// Pulses sent to idle workers that have not woken yet: each pulse claims one idle worker, so a second item queued
	// before the first wakes is not left waiting for a pulse that went nowhere.
	static int _wakes;
	const int HardLimit = 256;

	/// <summary>The most work items that run at the same time.</summary>
	internal static int MaxWorkers { get; set; } = Math.Max(4, Environment.ProcessorCount);

	/// <summary>The live workers, busy or idle; starvation can take it past <see cref="MaxWorkers"/> for a while.</summary>
	internal static int WorkerCount
	{
		get
		{
			lock (_gate)
				return _workers;
		}
	}

	/// <summary>How long an item waits with every worker busy before the pool adds a worker.</summary>
	internal static TimeSpan StarvationDelay { get; set; } = TimeSpan.FromMilliseconds(500);

	public static IAsyncAction RunAsync(WorkItemHandler handler) =>
		RunAsync(handler, WorkItemPriority.Normal, WorkItemOptions.None);

	public static IAsyncAction RunAsync(WorkItemHandler handler, WorkItemPriority priority) =>
		RunAsync(handler, priority, WorkItemOptions.None);

	public static IAsyncAction RunAsync(WorkItemHandler handler, WorkItemPriority priority, WorkItemOptions options)
	{
		if (handler == null) throw new ArgumentNullException(nameof(handler));
		if (priority < WorkItemPriority.Low || priority > WorkItemPriority.High)
			throw new ArgumentOutOfRangeException(nameof(priority));
		var item = new WorkItem(handler);
		bool spawn = false, watch = false;
		lock (_gate)
		{
			_queues[(int)WorkItemPriority.High - (int)priority].Enqueue(item);
			if (_idle > _wakes)
			{
				_wakes++;
				Monitor.Pulse(_gate);
			}
			else if (_workers < MaxWorkers)
			{
				_workers++;
				spawn = true;
			}
			else
				watch = true;
		}
		if (spawn)
			StartWorker();
		if (watch)
			WatchForStarvation(item);
		return item;
	}

	static void StartWorker() =>
		new Thread(Work) { IsBackground = true, Name = "Gtk4.WinUI ThreadPool" }.Start();

	/// <summary>
	/// Adds a worker when an item is still queued after <see cref="StarvationDelay"/> with every worker busy, as the
	/// Windows pool does, so items that wait for other items cannot deadlock a full pool.
	/// </summary>
	static void WatchForStarvation(WorkItem item)
	{
		Timer? timer = null;
		timer = new Timer(_ =>
		{
			timer!.Dispose();
			bool spawn = false;
			lock (_gate)
				if (!item.Dequeued && _idle == 0 && _workers < HardLimit)
				{
					_workers++;
					spawn = true;
				}
			if (spawn)
				StartWorker();
		}, null, StarvationDelay, Timeout.InfiniteTimeSpan);
	}

	static void Work()
	{
		while (true)
		{
			WorkItem? item = null;
			lock (_gate)
			{
				while (true)
				{
					foreach (var queue in _queues)
						if (queue.Count > 0)
						{
							item = queue.Dequeue();
							item.Dequeued = true;
							break;
						}
					if (item != null)
						break;
					_idle++;
					bool signalled = Monitor.Wait(_gate, TimeSpan.FromSeconds(10));
					_idle--;
					if (_wakes > 0)
						_wakes--;
					if (!signalled && AllEmpty())
					{
						_workers--;
						return;
					}
				}
			}
			item!.Run();
		}
	}

	static bool AllEmpty()
	{
		foreach (var queue in _queues)
			if (queue.Count > 0)
				return false;
		return true;
	}

	/// <summary>One queued item: the <see cref="IAsyncAction"/> the handler receives and the caller holds.</summary>
	sealed class WorkItem : IAsyncAction
	{
		static int _nextId;

		readonly WorkItemHandler _handler;
		readonly object _lock = new object();
		AsyncStatus _status = AsyncStatus.Started;
		bool _cancelRequested;
		bool _finished;
		bool _closed;
		bool _fired;
		Exception? _error;
		AsyncActionCompletedHandler? _completed;

		public WorkItem(WorkItemHandler handler)
		{
			_handler = handler;
			Id = (uint)Interlocked.Increment(ref _nextId);
		}

		public uint Id { get; }

		/// <summary>Set under the pool lock when a worker takes the item.</summary>
		public bool Dequeued { get; set; }

		public AsyncStatus Status
		{
			get
			{
				lock (_lock)
					return _cancelRequested && !_finished ? AsyncStatus.Canceled : _status;
			}
		}

		public Exception ErrorCode
		{
			get
			{
				lock (_lock)
					return _error!;
			}
		}

		public AsyncActionCompletedHandler Completed
		{
			get => _completed!;
			set
			{
				bool now;
				lock (_lock)
				{
					if (_completed != null)
						throw new InvalidOperationException("A completion handler has already been set.");
					_completed = value;
					now = _finished && !_fired;
					_fired |= now;
				}
				if (now)
					value?.Invoke(this, _status);
			}
		}

		public void Cancel()
		{
			lock (_lock)
				_cancelRequested = true;
		}

		public void Close() => _closed = true;

		public void GetResults()
		{
			lock (_lock)
			{
				if (_closed)
					throw new InvalidOperationException("The asynchronous operation is closed.");
				if (!_finished)
					throw new InvalidOperationException("The asynchronous operation has not completed.");
				if (_status == AsyncStatus.Error)
					throw _error!;
			}
		}

		public void Run()
		{
			bool skip;
			lock (_lock)
				skip = _cancelRequested;
			if (!skip)
			{
				try
				{
					_handler(this);
				}
				catch (Exception e)
				{
					lock (_lock)
						_error = e;
				}
			}
			AsyncActionCompletedHandler? handler;
			AsyncStatus status;
			lock (_lock)
			{
				_status = _error != null ? AsyncStatus.Error : _cancelRequested ? AsyncStatus.Canceled : AsyncStatus.Completed;
				_finished = true;
				status = _status;
				handler = _completed;
				_fired |= handler != null;
			}
			handler?.Invoke(this, status);
		}
	}
}
