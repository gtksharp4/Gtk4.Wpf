using System;
using global::Windows.Foundation;

namespace Microsoft.UI.Dispatching;

/// <summary>Arguments of the shutdown-starting events; a handler takes a deferral to delay the shutdown.</summary>
public sealed class DispatcherQueueShutdownStartingEventArgs
{
	readonly ShutdownGate _gate;

	internal DispatcherQueueShutdownStartingEventArgs(ShutdownGate gate)
	{
		_gate = gate;
	}

	/// <summary>
	/// Keeps the queue from finishing its shutdown until the deferral completes (on any thread). A deferral taken
	/// once the shutdown was already under way (the dispatcher itself was shut down) cannot delay it.
	/// </summary>
	public Deferral GetDeferral() => _gate.Take();
}

/// <summary>Counts the deferrals of one shutdown and runs the continuation once all completed.</summary>
sealed class ShutdownGate
{
	readonly object _lock = new object();
	readonly Action _proceed;
	int _count = 1;
	bool _released;

	public ShutdownGate(Action proceed)
	{
		_proceed = proceed;
	}

	public Deferral Take()
	{
		lock (_lock)
		{
			if (_released)
				return new Deferral(() => { });
			_count++;
		}
		return new Deferral(Release);
	}

	/// <summary>Drops one hold; the first call is the raiser's own, after the handlers returned.</summary>
	public void Release()
	{
		lock (_lock)
		{
			if (--_count > 0)
				return;
			_released = true;
		}
		_proceed();
	}
}
