using System.Threading;
using Microsoft.UI.Dispatching;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public class DispatcherQueueSystemTests
{
	[Fact]
	public void EnsureSystemDispatcherQueue_keeps_the_queue_of_the_thread_and_can_repeat()
	{
		DispatcherQueue? first = null, second = null, third = null;
		var thread = new Thread(() =>
		{
			first = DispatcherQueue.CreateForCurrentThread();
			first.EnsureSystemDispatcherQueue();
			first.EnsureSystemDispatcherQueue();
			second = DispatcherQueue.GetForCurrentThread();
			third = DispatcherQueue.CreateForCurrentThread();
		});
		thread.Start();
		thread.Join();
		Assert.NotNull(first);
		Assert.Same(first, second);
		Assert.Same(first, third);
	}
}
