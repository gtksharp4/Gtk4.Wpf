using System;
using System.Threading;

namespace Microsoft.UI.Dispatching;

/// <summary>
/// Holds an event loop that was started with <see cref="DispatcherRunOptions.ContinueOnQuit"/> open after an exit
/// request, until <see cref="Complete"/> is called (from any thread).
/// </summary>
public sealed class DispatcherExitDeferral
{
	readonly object _gate = new object();
	bool _completed;
	Action? _completedHandlers;

	public DispatcherExitDeferral()
	{
	}

	internal bool IsCompleted
	{
		get
		{
			lock (_gate)
				return _completed;
		}
	}

	/// <summary>Registers <paramref name="handler"/> to run once, now when the deferral already completed.</summary>
	internal void WhenCompleted(Action handler)
	{
		lock (_gate)
		{
			if (!_completed)
			{
				_completedHandlers += handler;
				return;
			}
		}
		handler();
	}

	/// <summary>Lets a waiting event loop exit. Later calls do nothing.</summary>
	public void Complete()
	{
		Action? handlers;
		lock (_gate)
		{
			if (_completed)
				return;
			_completed = true;
			handlers = _completedHandlers;
			_completedHandlers = null;
		}
		handlers?.Invoke();
	}
}
