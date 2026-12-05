namespace Microsoft.UI.Dispatching;

public sealed partial class DispatcherQueue
{
	/// <summary>
	/// Makes sure the calling thread has a dispatcher queue. On Windows this creates the OS system queue that a
	/// thread without a window needs; here the queue is the WindowsBase dispatcher of the thread, so only the
	/// managed queue is created (once). Calling it again, or on a thread that already has a queue, changes nothing.
	/// </summary>
	public void EnsureSystemDispatcherQueue() => CreateForCurrentThread();
}
