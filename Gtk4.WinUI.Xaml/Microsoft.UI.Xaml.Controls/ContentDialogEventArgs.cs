using System;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Counts the deferrals taken while an event is raised, and runs the continuation when all are done.</summary>
sealed class DeferralTracker
{
	int _pending;
	bool _raising;
	bool _finished;
	Action? _continue;

	public void Raise(Action raise, Action next)
	{
		_continue = next;
		_raising = true;
		try
		{
			raise();
		}
		finally
		{
			_raising = false;
		}
		TryFinish();
	}

	public void Take() => _pending++;

	public void Complete()
	{
		if (_pending > 0)
			_pending--;
		TryFinish();
	}

	void TryFinish()
	{
		if (_raising || _pending > 0 || _finished)
			return;
		_finished = true;
		_continue?.Invoke();
	}
}

public sealed class ContentDialogButtonClickEventArgs
{
	readonly DeferralTracker _tracker;

	internal ContentDialogButtonClickEventArgs(DeferralTracker tracker)
	{
		_tracker = tracker;
	}

	public bool Cancel { get; set; }

	public ContentDialogButtonClickDeferral GetDeferral()
	{
		_tracker.Take();
		return new ContentDialogButtonClickDeferral(_tracker);
	}
}

public sealed class ContentDialogButtonClickDeferral
{
	readonly DeferralTracker _tracker;
	bool _completed;

	internal ContentDialogButtonClickDeferral(DeferralTracker tracker)
	{
		_tracker = tracker;
	}

	public void Complete()
	{
		if (_completed)
			return;
		_completed = true;
		_tracker.Complete();
	}
}

public sealed class ContentDialogClosingEventArgs
{
	readonly DeferralTracker _tracker;

	internal ContentDialogClosingEventArgs(DeferralTracker tracker, ContentDialogResult result)
	{
		_tracker = tracker;
		Result = result;
	}

	public bool Cancel { get; set; }

	public ContentDialogResult Result { get; }

	public ContentDialogClosingDeferral GetDeferral()
	{
		_tracker.Take();
		return new ContentDialogClosingDeferral(_tracker);
	}
}

public sealed class ContentDialogClosingDeferral
{
	readonly DeferralTracker _tracker;
	bool _completed;

	internal ContentDialogClosingDeferral(DeferralTracker tracker)
	{
		_tracker = tracker;
	}

	public void Complete()
	{
		if (_completed)
			return;
		_completed = true;
		_tracker.Complete();
	}
}

public sealed class ContentDialogClosedEventArgs
{
	internal ContentDialogClosedEventArgs(ContentDialogResult result)
	{
		Result = result;
	}

	public ContentDialogResult Result { get; }
}

public sealed class ContentDialogOpenedEventArgs
{
	internal ContentDialogOpenedEventArgs()
	{
	}
}
