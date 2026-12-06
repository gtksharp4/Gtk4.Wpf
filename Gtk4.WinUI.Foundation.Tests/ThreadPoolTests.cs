using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Windows.Foundation;
using Windows.System.Threading;
using ThreadPool = Windows.System.Threading.ThreadPool;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>Windows.System.Threading.ThreadPool: running, errors, cancellation and priorities.</summary>
public sealed class ThreadPoolTests
{
	static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

	/// <summary>Occupies every worker, so that later items wait in the queue.</summary>
	sealed class Saturation : IDisposable
	{
		readonly List<SemaphoreSlim> _gates = new List<SemaphoreSlim>();
		readonly List<IAsyncAction> _items = new List<IAsyncAction>();
		readonly TimeSpan _delay = ThreadPool.StarvationDelay;

		public Saturation()
		{
			ThreadPool.StarvationDelay = TimeSpan.FromMinutes(5);
			// An earlier test can leave starvation-added workers idle past MaxWorkers (they retire after 10 s), so block
			// until every live worker runs one of these items, not just MaxWorkers of them.
			while (_gates.Count < ThreadPool.MaxWorkers || ThreadPool.WorkerCount > _gates.Count)
			{
				Assert.True(_gates.Count < 1024, "the pool kept adding workers");
				var gate = new SemaphoreSlim(0);
				using var started = new ManualResetEventSlim();
				_gates.Add(gate);
				_items.Add(ThreadPool.RunAsync(_ =>
				{
					started.Set();
					gate.Wait(Limit);
				}));
				Assert.True(started.Wait(Limit), "the pool did not start a blocker");
			}
		}

		public void ReleaseOne() => _gates[0].Release();

		bool _released;

		public void ReleaseAll()
		{
			if (_released)
				return;
			_released = true;
			foreach (var gate in _gates)
				gate.Release();
			foreach (var item in _items)
				item.AsTask().Wait(Limit);
		}

		public void Dispose()
		{
			ReleaseAll();
			ThreadPool.StarvationDelay = _delay;
		}
	}

	[Fact]
	public void RunAsync_runs_the_handler_on_another_thread_and_completes()
	{
		int caller = Environment.CurrentManagedThreadId, ran = -1;
		var action = ThreadPool.RunAsync(_ => ran = Environment.CurrentManagedThreadId);
		Assert.True(action.AsTask().Wait(Limit));
		Assert.NotEqual(-1, ran);
		Assert.NotEqual(caller, ran);
		Assert.Equal(AsyncStatus.Completed, action.Status);
		Assert.NotEqual(0u, action.Id);
		action.GetResults();
	}

	[Fact]
	public void The_handler_receives_the_item_it_belongs_to()
	{
		IAsyncAction? seen = null;
		var action = ThreadPool.RunAsync(operation => seen = operation);
		action.AsTask().Wait(Limit);
		Assert.Same(action, seen);
	}

	[Fact]
	public void A_completed_handler_set_after_completion_runs_at_once()
	{
		var action = ThreadPool.RunAsync(_ => { });
		SpinWait.SpinUntil(() => action.Status == AsyncStatus.Completed, Limit);
		AsyncStatus? status = null;
		action.Completed = (info, s) => status = s;
		Assert.Equal(AsyncStatus.Completed, status);
		Assert.Throws<InvalidOperationException>(() => action.Completed = (info, s) => { });
	}

	[Fact]
	public void An_exception_in_the_handler_is_the_error_of_the_item()
	{
		var boom = new InvalidOperationException("boom");
		var action = ThreadPool.RunAsync(_ => throw boom);
		var done = new ManualResetEventSlim();
		action.Completed = (info, s) => done.Set();
		Assert.True(done.Wait(Limit));
		Assert.Equal(AsyncStatus.Error, action.Status);
		Assert.Same(boom, action.ErrorCode);
		Assert.Same(boom, Assert.Throws<InvalidOperationException>(() => action.GetResults()));
	}

	[Fact]
	public void GetResults_before_completion_and_after_Close_throw()
	{
		using var release = new ManualResetEventSlim();
		var action = ThreadPool.RunAsync(_ => release.Wait(Limit));
		Assert.Throws<InvalidOperationException>(() => action.GetResults());
		release.Set();
		action.AsTask().Wait(Limit);
		action.Close();
		Assert.Throws<InvalidOperationException>(() => action.GetResults());
	}

	[Fact]
	public void A_cancelled_item_that_has_not_started_never_runs()
	{
		bool ran = false;
		IAsyncAction queued;
		using (var saturation = new Saturation())
		{
			queued = ThreadPool.RunAsync(_ => ran = true);
			queued.Cancel();
			Assert.Equal(AsyncStatus.Canceled, queued.Status);
			saturation.ReleaseAll();
		}
		var done = new ManualResetEventSlim();
		AsyncStatus? status = null;
		queued.Completed = (info, s) =>
		{
			status = s;
			done.Set();
		};
		Assert.True(done.Wait(Limit));
		Assert.False(ran);
		Assert.Equal(AsyncStatus.Canceled, status);
		Assert.Equal(AsyncStatus.Canceled, queued.Status);
	}

	[Fact]
	public void Cancel_while_running_shows_in_the_status_the_handler_sees()
	{
		using var started = new ManualResetEventSlim();
		AsyncStatus? seen = null;
		var action = ThreadPool.RunAsync(operation =>
		{
			started.Set();
			SpinWait.SpinUntil(() => operation.Status == AsyncStatus.Canceled, Limit);
			seen = operation.Status;
		});
		Assert.True(started.Wait(Limit));
		action.Cancel();
		SpinWait.SpinUntil(() => seen != null, Limit);
		Assert.Equal(AsyncStatus.Canceled, seen);
		Assert.Equal(AsyncStatus.Canceled, action.Status);
	}

	[Fact]
	public void Queued_items_start_in_priority_order_and_in_submission_order_within_a_priority()
	{
		var order = new List<string>();
		var items = new List<IAsyncAction>();
		using (var saturation = new Saturation())
		{
			void Add(string name, WorkItemPriority priority) =>
				items.Add(ThreadPool.RunAsync(_ => { lock (order) order.Add(name); }, priority));
			Add("low1", WorkItemPriority.Low);
			Add("normal1", WorkItemPriority.Normal);
			Add("high1", WorkItemPriority.High);
			Add("normal2", WorkItemPriority.Normal);
			Add("high2", WorkItemPriority.High);
			// One freed worker drains the queue alone, so the order it takes the items in is the start order.
			saturation.ReleaseOne();
			foreach (var item in items)
				Assert.True(item.AsTask().Wait(Limit));
		}
		Assert.Equal(new[] { "high1", "high2", "normal1", "normal2", "low1" }, order);
	}

	[Fact]
	public void The_options_overload_accepts_TimeSliced()
	{
		bool ran = false;
		ThreadPool.RunAsync(_ => ran = true, WorkItemPriority.High, WorkItemOptions.TimeSliced).AsTask().Wait(Limit);
		Assert.True(ran);
	}

	[Fact]
	public void Invalid_arguments_are_rejected()
	{
		Assert.Throws<ArgumentNullException>(() => { _ = ThreadPool.RunAsync(null!); });
		Assert.Throws<ArgumentOutOfRangeException>(() => { _ = ThreadPool.RunAsync(_ => { }, (WorkItemPriority)5); });
	}

	[Fact]
	public void Items_that_wait_for_other_items_do_not_deadlock_a_full_pool()
	{
		var delay = ThreadPool.StarvationDelay;
		ThreadPool.StarvationDelay = TimeSpan.FromMilliseconds(100);
		try
		{
			var outer = new List<IAsyncAction>();
			for (int i = 0; i < ThreadPool.MaxWorkers + 2; i++)
				outer.Add(ThreadPool.RunAsync(_ => ThreadPool.RunAsync(__ => { }).AsTask().Wait(Limit)));
			foreach (var item in outer)
			{
				Assert.True(item.AsTask().Wait(Limit), "a nested work item starved");
				Assert.Equal(AsyncStatus.Completed, item.Status);
			}
		}
		finally
		{
			ThreadPool.StarvationDelay = delay;
		}
	}

	[Fact]
	public void WorkItemOptions_is_a_flags_enum_over_uint()
	{
		Assert.Equal(typeof(uint), Enum.GetUnderlyingType(typeof(WorkItemOptions)));
		Assert.NotNull(Attribute.GetCustomAttribute(typeof(WorkItemOptions), typeof(FlagsAttribute)));
	}
}
