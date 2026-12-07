using global::Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// <see cref="GetDeferral"/>: a handler that needs time (an async check) takes a deferral; the tip stays open until
/// every deferral completed, and then closes unless <see cref="Cancel"/> was set meanwhile.
/// </summary>
public sealed partial class TeachingTipClosingEventArgs
{
	int _pending;
	bool _raised;
	global::System.Action? _whenDone;

	public Deferral GetDeferral()
	{
		_pending++;
		return new Deferral(() =>
		{
			_pending--;
			if (_raised && _pending == 0)
				_whenDone?.Invoke();
		});
	}

	/// <summary>True when a handler took a deferral that is not complete yet.</summary>
	internal bool IsDeferred => _pending > 0;

	/// <summary>Called once the handlers returned: <paramref name="whenDone"/> runs when the last deferral completes.</summary>
	internal void Raised(global::System.Action whenDone)
	{
		_raised = true;
		_whenDone = whenDone;
	}
}
