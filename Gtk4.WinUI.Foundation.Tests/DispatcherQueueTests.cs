using System;
using System.Threading;
using System.Windows.Threading;
using Microsoft.UI.Dispatching;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public class DispatcherQueueTests
{
	/// <summary>A thread that owns a queue and pumps its dispatcher.</summary>
	sealed class QueueThread : IDisposable
	{
		readonly Thread _thread;
		public DispatcherQueue Queue { get; private set; } = null!;
		public Dispatcher Dispatcher { get; private set; } = null!;
		public int ThreadId { get; private set; }

		public QueueThread()
		{
			var ready = new ManualResetEventSlim();
			_thread = new Thread(() =>
			{
				ThreadId = Environment.CurrentManagedThreadId;
				Dispatcher = Dispatcher.CurrentDispatcher;
				Queue = DispatcherQueue.CreateForCurrentThread();
				// One empty frame marks the dispatcher as pumping, so other threads queue to it instead of running inline.
				Dispatcher.PushFrame(new DispatcherFrame { Continue = false });
				ready.Set();
				Dispatcher.Run();
			}) { IsBackground = true };
			_thread.Start();
			ready.Wait();
		}

		public void Dispose()
		{
			Dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
			_thread.Join(5000);
		}
	}

	[Fact]
	public void GetForCurrentThread_is_null_on_a_thread_without_a_queue()
	{
		DispatcherQueue? seen = new DispatcherQueue_Placeholder().Value;
		Assert.Null(seen);
	}

	sealed class DispatcherQueue_Placeholder
	{
		public DispatcherQueue? Value { get; }

		public DispatcherQueue_Placeholder()
		{
			DispatcherQueue? result = null;
			var t = new Thread(() => result = DispatcherQueue.GetForCurrentThread());
			t.Start();
			t.Join();
			Value = result;
		}
	}

	[Fact]
	public void CreateForCurrentThread_is_idempotent_and_visible_to_GetForCurrentThread()
	{
		using var qt = new QueueThread();
		DispatcherQueue? again = null;
		var done = new ManualResetEventSlim();
		qt.Queue.TryEnqueue(() =>
		{
			again = DispatcherQueue.GetForCurrentThread();
			done.Set();
		});
		Assert.True(done.Wait(5000));
		Assert.Same(qt.Queue, again);
	}

	[Fact]
	public void TryEnqueue_runs_the_callback_on_the_queue_thread()
	{
		using var qt = new QueueThread();
		int ran = -1;
		var done = new ManualResetEventSlim();
		Assert.True(qt.Queue.TryEnqueue(() =>
		{
			ran = Environment.CurrentManagedThreadId;
			done.Set();
		}));
		Assert.True(done.Wait(5000));
		Assert.Equal(qt.ThreadId, ran);
		Assert.False(qt.Queue.HasThreadAccess);
	}


	sealed class Probe : Microsoft.UI.Xaml.DependencyObject
	{
	}

	[Fact]
	public void DispatcherQueue_of_an_object_is_the_queue_of_its_creating_thread_from_any_thread()
	{
		using var qt = new QueueThread();
		Probe? probe = null;
		var created = new ManualResetEventSlim();
		qt.Queue.TryEnqueue(() =>
		{
			probe = new Probe();
			created.Set();
		});
		Assert.True(created.Wait(5000));
		var seen = System.Threading.Tasks.Task.Run(() => probe!.DispatcherQueue).GetAwaiter().GetResult();
		Assert.Same(qt.Queue, seen);
		Assert.False(seen.HasThreadAccess);
		int ran = -1;
		var done = new ManualResetEventSlim();
		Assert.True(seen.TryEnqueue(() =>
		{
			ran = Environment.CurrentManagedThreadId;
			done.Set();
		}));
		Assert.True(done.Wait(5000));
		Assert.Equal(qt.ThreadId, ran);
	}
	[Fact]
	public void A_higher_priority_runs_before_a_lower_one_queued_earlier()
	{
		using var qt = new QueueThread();
		var order = new System.Collections.Concurrent.ConcurrentQueue<string>();
		var gate = new ManualResetEventSlim();
		var done = new CountdownEvent(2);
		qt.Queue.TryEnqueue(() => gate.Wait(5000));
		qt.Queue.TryEnqueue(DispatcherQueuePriority.Low, () => { order.Enqueue("low"); done.Signal(); });
		qt.Queue.TryEnqueue(DispatcherQueuePriority.High, () => { order.Enqueue("high"); done.Signal(); });
		gate.Set();
		Assert.True(done.Wait(5000));
		Assert.Equal(new[] { "high", "low" }, order.ToArray());
	}

	[Fact]
	public void The_timer_ticks_repeatedly_and_stops()
	{
		using var qt = new QueueThread();
		Func<bool>? fire = null;
		var oldSchedule = DispatcherTimer.ScheduleAction;
		var oldRemove = DispatcherTimer.RemoveSourceAction;
		DispatcherTimer.ScheduleAction = (ms, cb) => { fire = cb; return 1; };
		DispatcherTimer.RemoveSourceAction = id => fire = null;
		try
		{
			int ticks = 0;
			DispatcherQueueTimer? timer = null;
			var started = new ManualResetEventSlim();
			qt.Queue.TryEnqueue(() =>
			{
				timer = qt.Queue.CreateTimer();
				timer.Interval = TimeSpan.FromMilliseconds(5);
				timer.Tick += (s, e) => ticks++;
				timer.Start();
				started.Set();
			});
			Assert.True(started.Wait(5000));
			Assert.True(timer!.IsRunning);
			Assert.True(timer.IsRepeating);
			var run = new ManualResetEventSlim();
			qt.Queue.TryEnqueue(() =>
			{
				fire!();
				fire!();
				timer.Stop();
				run.Set();
			});
			Assert.True(run.Wait(5000));
			Assert.Equal(2, ticks);
			Assert.False(timer.IsRunning);
		}
		finally
		{
			DispatcherTimer.ScheduleAction = oldSchedule;
			DispatcherTimer.RemoveSourceAction = oldRemove;
		}
	}

	[Fact]
	public void A_non_repeating_timer_stops_after_one_tick()
	{
		using var qt = new QueueThread();
		Func<bool>? fire = null;
		var oldSchedule = DispatcherTimer.ScheduleAction;
		DispatcherTimer.ScheduleAction = (ms, cb) => { fire = cb; return 1; };
		try
		{
			int ticks = 0;
			bool running = true;
			var done = new ManualResetEventSlim();
			qt.Queue.TryEnqueue(() =>
			{
				var timer = qt.Queue.CreateTimer();
				timer.IsRepeating = false;
				timer.Tick += (s, e) => ticks++;
				timer.Start();
				fire!();
				running = timer.IsRunning;
				done.Set();
			});
			Assert.True(done.Wait(5000));
			Assert.Equal(1, ticks);
			Assert.False(running);
		}
		finally
		{
			DispatcherTimer.ScheduleAction = oldSchedule;
		}
	}

	[Fact]
	public void The_synchronization_context_posts_to_the_queue_and_sends_inline_on_the_thread()
	{
		using var qt = new QueueThread();
		var context = new DispatcherQueueSynchronizationContext(qt.Queue);
		int posted = -1;
		var done = new ManualResetEventSlim();
		context.Post(_ => { posted = Environment.CurrentManagedThreadId; done.Set(); }, null);
		Assert.True(done.Wait(5000));
		Assert.Equal(qt.ThreadId, posted);

		int sent = -1;
		context.Send(_ => sent = Environment.CurrentManagedThreadId, null);
		Assert.Equal(qt.ThreadId, sent);
		Assert.IsType<DispatcherQueueSynchronizationContext>(context.CreateCopy());
	}
}
