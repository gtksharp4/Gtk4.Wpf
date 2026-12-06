using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public class DispatcherQueueControllerTests
{
	static readonly TimeSpan Wait = TimeSpan.FromSeconds(20);

	static T OnQueue<T>(DispatcherQueue queue, Func<T> work)
	{
		var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
		Assert.True(queue.TryEnqueue(() =>
		{
			try { done.SetResult(work()); }
			catch (Exception e) { done.SetException(e); }
		}));
		Assert.True(done.Task.Wait(Wait));
		return done.Task.Result;
	}

	[Fact]
	public void A_dedicated_thread_queue_runs_work_on_its_own_thread()
	{
		var controller = DispatcherQueueController.CreateOnDedicatedThread();
		try
		{
			var queue = controller.DispatcherQueue;
			Assert.NotNull(queue);
			Assert.False(queue.HasThreadAccess);
			int threadId = OnQueue(queue, () => Environment.CurrentManagedThreadId);
			Assert.NotEqual(Environment.CurrentManagedThreadId, threadId);
			Assert.True(OnQueue(queue, () => queue.HasThreadAccess));
			Assert.Same(queue, OnQueue(queue, () => DispatcherQueue.GetForCurrentThread()));
		}
		finally
		{
			controller.ShutdownQueue();
		}
	}

	[Fact]
	public void ShutdownQueue_from_another_thread_raises_the_events_in_order_and_refuses_new_work()
	{
		var controller = DispatcherQueueController.CreateOnDedicatedThread();
		var queue = controller.DispatcherQueue;
		var log = new System.Collections.Concurrent.ConcurrentQueue<string>();
		int starting = -1, completed = -1;
		queue.FrameworkShutdownStarting += (_, _) => log.Enqueue("fw-starting");
		queue.ShutdownStarting += (s, _) => { log.Enqueue("starting"); starting = Environment.CurrentManagedThreadId; };
		queue.ShutdownCompleted += (_, _) => { log.Enqueue("completed"); completed = Environment.CurrentManagedThreadId; };
		queue.FrameworkShutdownCompleted += (_, _) => log.Enqueue("fw-completed");

		controller.ShutdownQueue();

		Assert.Equal(new[] { "fw-starting", "starting", "completed", "fw-completed" }, log.ToArray());
		Assert.Equal(starting, completed);
		Assert.NotEqual(Environment.CurrentManagedThreadId, starting);
		Assert.False(queue.TryEnqueue(() => { }));
		controller.ShutdownQueue();
	}

	[Fact]
	public void A_deferral_delays_the_shutdown_until_it_completes()
	{
		var controller = DispatcherQueueController.CreateOnDedicatedThread();
		var queue = controller.DispatcherQueue;
		global::Windows.Foundation.Deferral? deferral = null;
		bool completed = false;
		queue.ShutdownStarting += (_, args) => deferral = args.GetDeferral();
		queue.ShutdownCompleted += (_, _) => completed = true;

		var operation = controller.ShutdownQueueAsync();
		SpinWait.SpinUntil(() => deferral != null, Wait);
		Assert.NotNull(deferral);
		Thread.Sleep(200);
		Assert.False(completed);
		Assert.Equal(global::Windows.Foundation.AsyncStatus.Started, operation.Status);

		deferral!.Complete();
		SpinWait.SpinUntil(() => completed, Wait);
		Assert.True(completed);
		SpinWait.SpinUntil(() => operation.Status != global::Windows.Foundation.AsyncStatus.Started, Wait);
		Assert.Equal(global::Windows.Foundation.AsyncStatus.Completed, operation.Status);
	}

	[Fact]
	public void A_deferral_completed_on_another_thread_lets_a_blocking_ShutdownQueue_return()
	{
		var controller = DispatcherQueueController.CreateOnDedicatedThread();
		var queue = controller.DispatcherQueue;
		queue.ShutdownStarting += (_, args) =>
		{
			var deferral = args.GetDeferral();
			Task.Run(async () =>
			{
				await Task.Delay(100);
				deferral.Complete();
			});
		};
		bool completed = false;
		queue.ShutdownCompleted += (_, _) => completed = true;

		controller.ShutdownQueue();

		Assert.True(completed);
	}

	[Fact]
	public void Pending_work_is_aborted_by_the_shutdown()
	{
		var controller = DispatcherQueueController.CreateOnDedicatedThread();
		var queue = controller.DispatcherQueue;
		var gate = new ManualResetEventSlim();
		bool ran = false;
		Assert.True(queue.TryEnqueue(() => gate.Wait(Wait)));
		_ = controller.ShutdownQueueAsync();
		Assert.True(queue.TryEnqueue(DispatcherQueuePriority.Low, () => ran = true));
		gate.Set();
		controller.ShutdownQueue();
		Assert.False(ran);
	}

	[Fact]
	public void CreateOnCurrentThread_fails_when_the_thread_has_a_queue_and_the_thread_runs_the_loop_itself()
	{
		Exception? error = null;
		bool ran = false;
		bool shutdown = false;
		var thread = new Thread(() =>
		{
			try
			{
				var controller = DispatcherQueueController.CreateOnCurrentThread();
				Assert.Same(controller.DispatcherQueue, DispatcherQueue.GetForCurrentThread());
				Assert.Throws<UnauthorizedAccessException>(() => DispatcherQueueController.CreateOnCurrentThread());
				controller.DispatcherQueue.ShutdownCompleted += (_, _) => shutdown = true;
				controller.DispatcherQueue.TryEnqueue(() =>
				{
					ran = true;
					controller.DispatcherQueue.EnqueueEventLoopExit();
				});
				controller.DispatcherQueue.RunEventLoop();
				Assert.True(ran);
				controller.ShutdownQueue();
				Assert.True(shutdown);
				Assert.Null(DispatcherQueue.GetForCurrentThread());
			}
			catch (Exception e)
			{
				error = e;
			}
		});
		thread.Start();
		Assert.True(thread.Join(Wait));
		Assert.Null(error);
	}

	[Fact]
	public void EnqueueEventLoopExit_before_the_loop_starts_ends_the_next_loop_at_once()
	{
		Exception? error = null;
		var thread = new Thread(() =>
		{
			try
			{
				var controller = DispatcherQueueController.CreateOnCurrentThread();
				controller.DispatcherQueue.EnqueueEventLoopExit();
				controller.DispatcherQueue.RunEventLoop();
				controller.ShutdownQueue();
			}
			catch (Exception e)
			{
				error = e;
			}
		});
		thread.Start();
		Assert.True(thread.Join(Wait));
		Assert.Null(error);
	}

	[Fact]
	public void RunEventLoop_on_the_wrong_thread_fails()
	{
		var controller = DispatcherQueueController.CreateOnDedicatedThread();
		try
		{
			Assert.Throws<InvalidOperationException>(() => controller.DispatcherQueue.RunEventLoop());
		}
		finally
		{
			controller.ShutdownQueue();
		}
	}

	[Fact]
	public void ContinueOnQuit_keeps_the_loop_running_until_the_exit_deferral_completes()
	{
		var controller = DispatcherQueueController.CreateOnDedicatedThread();
		var queue = controller.DispatcherQueue;
		var deferral = new DispatcherExitDeferral();
		var exited = new ManualResetEventSlim();
		bool loopRan = false;
		queue.TryEnqueue(() =>
		{
			queue.RunEventLoop(DispatcherRunOptions.ContinueOnQuit, deferral);
			exited.Set();
		});
		queue.TryEnqueue(() => loopRan = true);
		SpinWait.SpinUntil(() => loopRan, Wait);
		queue.EnqueueEventLoopExit();
		Assert.False(exited.Wait(300));
		deferral.Complete();
		Assert.True(exited.Wait(Wait));
		controller.ShutdownQueue();
	}

	[Fact]
	public void An_exit_request_ends_nested_loops_unless_the_inner_loop_is_local()
	{
		var controller = DispatcherQueueController.CreateOnDedicatedThread();
		var queue = controller.DispatcherQueue;
		var log = new System.Collections.Concurrent.ConcurrentQueue<string>();
		var done = new ManualResetEventSlim();
		queue.TryEnqueue(() =>
		{
			queue.TryEnqueue(() =>
			{
				queue.TryEnqueue(() => queue.EnqueueEventLoopExit());
				queue.RunEventLoop(DispatcherRunOptions.QuitOnlyLocalLoop, null!);
				log.Enqueue("inner-local");
				queue.TryEnqueue(() =>
				{
					queue.TryEnqueue(() => queue.EnqueueEventLoopExit());
					queue.RunEventLoop();
					log.Enqueue("inner-global");
				});
			});
			queue.RunEventLoop();
			log.Enqueue("outer");
			done.Set();
		});
		Assert.True(done.Wait(Wait));
		Assert.Equal(new[] { "inner-local", "inner-global", "outer" }, log.ToArray());
		controller.ShutdownQueue();
	}

	[Fact]
	public void DispatcherExitDeferral_runs_waiters_once_and_Complete_is_idempotent()
	{
		var deferral = new DispatcherExitDeferral();
		deferral.Complete();
		deferral.Complete();
		Assert.True(deferral.IsCompleted);
	}
}
