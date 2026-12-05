using System;

namespace Windows.Foundation;

public delegate void DeferralCompletedHandler();

/// <summary>Lets an event handler finish its work after the handler returns; the raiser supplies the handler.</summary>
public sealed class Deferral : IDisposable
{
	DeferralCompletedHandler? _handler;

	public Deferral(DeferralCompletedHandler handler)
	{
		_handler = handler ?? throw new ArgumentNullException(nameof(handler));
	}

	/// <summary>Reports completion once; later calls do nothing.</summary>
	public void Complete() => global::System.Threading.Interlocked.Exchange(ref _handler, null)?.Invoke();

	public void Dispose() => Complete();
}
