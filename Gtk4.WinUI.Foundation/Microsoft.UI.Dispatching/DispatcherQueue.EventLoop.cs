using System;
using System.Collections.Generic;
using System.Windows.Threading;

namespace Microsoft.UI.Dispatching;

public sealed partial class DispatcherQueue
{
	sealed class LoopState
	{
		public DispatcherFrame Frame = new DispatcherFrame();
		public DispatcherRunOptions Options;
		public DispatcherExitDeferral? Deferral;
	}

	readonly List<LoopState> _loops = new List<LoopState>();
	bool _exitPending;

	/// <summary>Runs the queue's event loop on the calling thread until <see cref="EnqueueEventLoopExit"/>.</summary>
	/// <exception cref="InvalidOperationException">The calling thread does not own the queue.</exception>
	public void RunEventLoop() => RunEventLoop(DispatcherRunOptions.None, null!);

	/// <summary>
	/// Runs the queue's event loop. An exit request ends the innermost running loop and, unless that loop was started
	/// with <see cref="DispatcherRunOptions.QuitOnlyLocalLoop"/>, the loops around it too. With
	/// <see cref="DispatcherRunOptions.ContinueOnQuit"/> a loop that was given a <paramref name="deferral"/> keeps
	/// running after the request until the deferral completes. A loop also ends when the queue shuts down.
	/// </summary>
	/// <exception cref="InvalidOperationException">The calling thread does not own the queue.</exception>
	public void RunEventLoop(DispatcherRunOptions options, DispatcherExitDeferral deferral)
	{
		_dispatcher.VerifyAccess();
		var state = new LoopState { Options = options, Deferral = deferral };
		_loops.Add(state);
		try
		{
			if (_exitPending)
			{
				_exitPending = false;
				RequestQuit(state);
			}
			if (state.Frame.Continue)
				Dispatcher.PushFrame(state.Frame);
		}
		finally
		{
			_loops.Remove(state);
		}
		if ((options & DispatcherRunOptions.QuitOnlyLocalLoop) == 0 && _loops.Count > 0 && !state.Frame.Continue
			&& !_dispatcher.HasShutdownStarted)
			RequestQuit(_loops[_loops.Count - 1]);
	}

	/// <summary>Asks the running event loop to exit; callable from any thread, and when no loop runs yet, the next one exits at once.</summary>
	public void EnqueueEventLoopExit() =>
		TryEnqueue(DispatcherQueuePriority.High, () =>
		{
			if (_loops.Count == 0)
				_exitPending = true;
			else
				RequestQuit(_loops[_loops.Count - 1]);
		});

	void RequestQuit(LoopState state)
	{
		var deferral = state.Deferral;
		if ((state.Options & DispatcherRunOptions.ContinueOnQuit) != 0 && deferral != null && !deferral.IsCompleted)
		{
			deferral.WhenCompleted(() =>
			{
				if (_dispatcher.CheckAccess())
					state.Frame.Continue = false;
				else
					TryEnqueue(DispatcherQueuePriority.High, () => state.Frame.Continue = false);
			});
			return;
		}
		state.Frame.Continue = false;
	}
}
