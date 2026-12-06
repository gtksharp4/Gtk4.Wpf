using System;
using System.Threading;
using Windows.Foundation;

namespace Windows.ApplicationModel;

/// <summary>Counts the deferrals handed to the handlers of one event, so the raiser can wait for all of them.</summary>
sealed class DeferralGroup
{
	int _pending;
	readonly Action? _allCompleted;

	public DeferralGroup(Action? allCompleted = null)
	{
		_allCompleted = allCompleted;
	}

	/// <summary>The deferrals taken and not yet completed.</summary>
	public int Pending => Volatile.Read(ref _pending);

	public Deferral Take()
	{
		Interlocked.Increment(ref _pending);
		return new Deferral(Release);
	}

	void Release()
	{
		if (Interlocked.Decrement(ref _pending) == 0)
			_allCompleted?.Invoke();
	}
}

/// <summary>Completes the suspending work a handler deferred; calling it again does nothing.</summary>
public sealed class SuspendingDeferral
{
	Deferral? _inner;

	internal SuspendingDeferral(Deferral inner)
	{
		_inner = inner;
	}

	public void Complete() => Interlocked.Exchange(ref _inner, null)?.Complete();
}

/// <summary>The suspension a handler may defer, up to <see cref="Deadline"/>.</summary>
public sealed class SuspendingOperation
{
	readonly DeferralGroup _group;

	internal SuspendingOperation(DateTimeOffset deadline, Action? allCompleted = null)
	{
		Deadline = deadline;
		_group = new DeferralGroup(allCompleted);
	}

	public DateTimeOffset Deadline { get; }

	/// <summary>The deferrals taken and not yet completed.</summary>
	internal int PendingDeferrals => _group.Pending;

	public SuspendingDeferral GetDeferral() => new SuspendingDeferral(_group.Take());
}

public sealed class SuspendingEventArgs
{
	internal SuspendingEventArgs(SuspendingOperation operation)
	{
		SuspendingOperation = operation ?? throw new ArgumentNullException(nameof(operation));
	}

	public SuspendingOperation SuspendingOperation { get; }
}

public sealed class EnteredBackgroundEventArgs
{
	readonly DeferralGroup _group;

	internal EnteredBackgroundEventArgs(Action? allCompleted = null)
	{
		_group = new DeferralGroup(allCompleted);
	}

	internal int PendingDeferrals => _group.Pending;

	public Deferral GetDeferral() => _group.Take();
}

public sealed class LeavingBackgroundEventArgs
{
	readonly DeferralGroup _group;

	internal LeavingBackgroundEventArgs(Action? allCompleted = null)
	{
		_group = new DeferralGroup(allCompleted);
	}

	internal int PendingDeferrals => _group.Pending;

	public Deferral GetDeferral() => _group.Take();
}
