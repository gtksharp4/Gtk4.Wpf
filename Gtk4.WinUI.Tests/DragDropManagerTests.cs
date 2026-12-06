using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Content;
using Microsoft.UI.Input.DragDrop;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.Graphics;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Microsoft.UI.Input.DragDrop: a drag driven over the islands of a window.</summary>
public class DragDropManagerTests : GtkTestBase
{
	sealed class RecordingTarget : IDropOperationTarget
	{
		readonly string _name;
		readonly List<string> _log;

		public RecordingTarget(string name, List<string> log)
		{
			_name = name;
			_log = log;
		}

		public DataPackageOperation Accept { get; set; } = DataPackageOperation.Copy;

		public bool Fail { get; set; }

		public TaskCompletionSource<DataPackageOperation>? Gate { get; set; }

		public Point LastPosition { get; private set; }

		public IAsyncOperation<DataPackageOperation> EnterAsync(DragInfo dragInfo, DragUIOverride ui)
		{
			_log.Add(_name + ".enter");
			LastPosition = dragInfo.Position;
			ui.Caption = "into " + _name;
			if (Gate != null)
				return Windows.Foundation.Async.FromTask(Gate.Task);
			return Windows.Foundation.Async.FromTask(Task.FromResult(Accept));
		}

		public IAsyncOperation<DataPackageOperation> OverAsync(DragInfo dragInfo, DragUIOverride ui)
		{
			_log.Add(_name + ".over");
			LastPosition = dragInfo.Position;
			return Windows.Foundation.Async.FromTask(Task.FromResult(Accept));
		}

		public IAsyncAction LeaveAsync(DragInfo dragInfo)
		{
			_log.Add(_name + ".leave");
			return Windows.Foundation.Async.FromTask((Task)Task.CompletedTask);
		}

		public IAsyncOperation<DataPackageOperation> DropAsync(DragInfo dragInfo)
		{
			_log.Add(_name + ".drop " + dragInfo.Data.Contains(StandardDataFormats.Text));
			LastPosition = dragInfo.Position;
			if (Fail)
				return Windows.Foundation.Async.FromTask(Task.FromException<DataPackageOperation>(new InvalidOperationException()));
			return Windows.Foundation.Async.FromTask(Task.FromResult(Accept));
		}
	}

	sealed class Rig : IDisposable
	{
		public OverlayHarness Harness = new OverlayHarness(600, 400);
		public DesktopChildSiteBridge BridgeA = null!;
		public DesktopChildSiteBridge BridgeB = null!;
		public ContentIsland A = null!;
		public ContentIsland B = null!;
		public DragDropManager ManagerA = null!;
		public DragDropManager ManagerB = null!;
		public List<string> Log = new List<string>();
		public RecordingTarget TargetA = null!;
		public RecordingTarget TargetB = null!;

		public Rig()
		{
			var compositor = Harness.Window.Compositor;
			BridgeA = DesktopChildSiteBridge.Create(compositor, Harness.Window.AppWindow.Id);
			BridgeB = DesktopChildSiteBridge.Create(compositor, Harness.Window.AppWindow.Id);
			A = ContentIsland.Create(compositor.CreateContainerVisual());
			B = ContentIsland.Create(compositor.CreateContainerVisual());
			BridgeA.Connect(A);
			BridgeB.Connect(B);
			float scale = Harness.Window.DisplayScale;
			BridgeA.MoveAndResize(new RectInt32(0, 0, (int)(200 * scale), (int)(200 * scale)));
			BridgeB.MoveAndResize(new RectInt32((int)(300 * scale), 0, (int)(200 * scale), (int)(200 * scale)));
			BridgeA.Show();
			BridgeB.Show();
			ManagerA = DragDropManager.GetForIsland(A);
			ManagerB = DragDropManager.GetForIsland(B);
			TargetA = new RecordingTarget("A", Log);
			TargetB = new RecordingTarget("B", Log);
			ManagerA.TargetRequested += (s, e) => e.SetTarget(TargetA);
			ManagerB.TargetRequested += (s, e) => e.SetTarget(TargetB);
		}

		public DragOperation NewOperation(DataPackageOperation allowed = DataPackageOperation.Copy | DataPackageOperation.Move)
		{
			var op = new DragOperation { AllowedOperations = allowed };
			op.Data.SetText("payload");
			return op;
		}

		public void Dispose()
		{
			ManagerA.Dispose();
			ManagerB.Dispose();
			BridgeA.Dispose();
			BridgeB.Dispose();
			Harness.Dispose();
		}
	}

	static void Wait(IAsyncOperation<DataPackageOperation> operation) =>
		Assert.True(OverlayHarness.Pump(() => operation.Status != AsyncStatus.Started));

	[Fact]
	public void A_drag_enters_moves_over_and_drops_on_the_island_under_the_pointer()
	{
		Run(() =>
		{
			using var rig = new Rig();
			var op = rig.NewOperation();
			var result = op.StartAsync(rig.ManagerA, new Point(10, 20));
			Assert.Equal(new[] { "A.enter" }, rig.Log);
			Assert.Equal(new Point(10, 20), rig.TargetA.LastPosition);

			op.Move(new Point(50, 60), DragDropModifiers.LeftButton);
			Assert.Equal(new[] { "A.enter", "A.over" }, rig.Log);
			Assert.Equal(new Point(50, 60), rig.TargetA.LastPosition);

			op.Release(new Point(70, 80), DragDropModifiers.None);
			Wait(result);
			Assert.Equal(AsyncStatus.Completed, result.Status);
			Assert.Equal(DataPackageOperation.Copy, result.GetResults());
			Assert.Equal(new[] { "A.enter", "A.over", "A.over", "A.drop True" }, rig.Log);
		});
	}

	[Fact]
	public void Moving_to_another_island_leaves_the_first_and_enters_the_second_with_its_own_coordinates()
	{
		Run(() =>
		{
			using var rig = new Rig();
			var op = rig.NewOperation();
			var result = op.StartAsync(rig.ManagerA, new Point(10, 10));
			op.Move(new Point(350, 40), DragDropModifiers.LeftButton);
			Assert.Equal(new[] { "A.enter", "A.leave", "B.enter" }, rig.Log);
			Assert.Equal(50, rig.TargetB.LastPosition.X, 1.0);
			Assert.Equal(40, rig.TargetB.LastPosition.Y, 1.0);

			op.Move(new Point(550, 300), DragDropModifiers.LeftButton);
			Assert.Equal(new[] { "A.enter", "A.leave", "B.enter", "B.leave" }, rig.Log);
			op.Release(new Point(550, 300), DragDropModifiers.None);
			Wait(result);
			Assert.Equal(DataPackageOperation.None, result.GetResults());
			Assert.Equal(4, rig.Log.Count);
		});
	}

	[Fact]
	public void A_target_that_accepts_nothing_gets_Leave_instead_of_Drop_and_the_result_is_limited_to_the_allowed_operations()
	{
		Run(() =>
		{
			using var rig = new Rig();
			rig.TargetA.Accept = DataPackageOperation.None;
			var op = rig.NewOperation();
			var result = op.StartAsync(rig.ManagerA, new Point(10, 10));
			op.Release(new Point(20, 20), DragDropModifiers.None);
			Wait(result);
			Assert.Equal(DataPackageOperation.None, result.GetResults());
			Assert.Equal("A.leave", rig.Log.Last());

			rig.Log.Clear();
			rig.TargetA.Accept = DataPackageOperation.Link;
			var second = rig.NewOperation(DataPackageOperation.Copy);
			var limited = second.StartAsync(rig.ManagerA, new Point(10, 10));
			second.Release(new Point(20, 20), DragDropModifiers.None);
			Wait(limited);
			Assert.Equal(DataPackageOperation.None, limited.GetResults());
		});
	}

	[Fact]
	public void Cancel_leaves_the_target_and_completes_with_None_and_a_failing_drop_completes_with_None()
	{
		Run(() =>
		{
			using var rig = new Rig();
			var op = rig.NewOperation();
			var result = op.StartAsync(rig.ManagerA, new Point(10, 10));
			op.Cancel();
			Wait(result);
			Assert.Equal(DataPackageOperation.None, result.GetResults());
			Assert.Equal(new[] { "A.enter", "A.leave" }, rig.Log);

			rig.Log.Clear();
			rig.TargetA.Fail = true;
			var failing = rig.NewOperation();
			var failed = failing.StartAsync(rig.ManagerA, new Point(10, 10));
			failing.Release(new Point(10, 10), DragDropModifiers.None);
			Wait(failed);
			Assert.Equal(DataPackageOperation.None, failed.GetResults());
		});
	}

	[Fact]
	public void Closing_the_window_cancels_a_running_drag()
	{
		Run(() =>
		{
			using var rig = new Rig();
			var op = rig.NewOperation();
			var result = op.StartAsync(rig.ManagerA, new Point(10, 10));
			rig.Harness.Window.Close();
			Wait(result);
			Assert.Equal(DataPackageOperation.None, result.GetResults());
		});
	}

	[Fact]
	public void The_calls_of_a_target_run_one_after_the_other_even_when_Enter_is_still_pending()
	{
		Run(() =>
		{
			using var rig = new Rig();
			rig.TargetA.Gate = new TaskCompletionSource<DataPackageOperation>();
			var op = rig.NewOperation();
			var result = op.StartAsync(rig.ManagerA, new Point(10, 10));
			op.Move(new Point(30, 30), DragDropModifiers.LeftButton);
			op.Release(new Point(30, 30), DragDropModifiers.None);
			Assert.Equal(new[] { "A.enter" }, rig.Log);
			Assert.Equal(AsyncStatus.Started, result.Status);

			rig.TargetA.Gate.SetResult(DataPackageOperation.Move);
			Wait(result);
			Assert.Equal(new[] { "A.enter", "A.over", "A.over", "A.drop True" }, rig.Log);
			Assert.Equal(DataPackageOperation.Copy, result.GetResults());
		});
	}

	[Fact]
	public void An_island_without_a_target_handler_or_a_hidden_island_takes_no_part()
	{
		Run(() =>
		{
			using var rig = new Rig();
			rig.BridgeB.Hide();
			var op = rig.NewOperation();
			var result = op.StartAsync(rig.ManagerA, new Point(10, 10));
			op.Move(new Point(350, 40), DragDropModifiers.LeftButton);
			Assert.Equal(new[] { "A.enter", "A.leave" }, rig.Log);
			op.Release(new Point(350, 40), DragDropModifiers.None);
			Wait(result);
			Assert.Equal(DataPackageOperation.None, result.GetResults());
		});
	}

	[Fact]
	public void Managers_are_one_per_island_and_the_operation_validates_its_use()
	{
		Run(() =>
		{
			using var rig = new Rig();
			Assert.Same(rig.ManagerA, DragDropManager.GetForIsland(rig.A));
			Assert.NotSame(rig.ManagerA, rig.ManagerB);
			Assert.False(rig.ManagerA.AreConcurrentOperationsEnabled);
			rig.ManagerA.AreConcurrentOperationsEnabled = true;
			Assert.True(rig.ManagerA.AreConcurrentOperationsEnabled);
			Assert.Throws<ArgumentNullException>(() => DragDropManager.GetForIsland(null!));

			var op = rig.NewOperation();
			Assert.Throws<ArgumentNullException>(() => op.StartAsync(null!, new Point(0, 0)));
			var running = op.StartAsync(rig.ManagerA, new Point(1, 1));
			Assert.Throws<InvalidOperationException>(() => op.StartAsync(rig.ManagerA, new Point(1, 1)));
			Assert.Throws<InvalidOperationException>(() => rig.NewOperation().StartAsync(rig.ManagerB, new Point(1, 1)));
			op.Dispose();
			Wait(running);

			var lone = ContentIsland.Create(new Microsoft.UI.Composition.Compositor().CreateContainerVisual());
			var loneManager = DragDropManager.GetForIsland(lone);
			Assert.Throws<InvalidOperationException>(() => rig.NewOperation().StartAsync(loneManager, new Point(1, 1)));
			var disposed = DragDropManager.GetForIsland(rig.B);
			disposed.Dispose();
			Assert.NotSame(disposed, DragDropManager.GetForIsland(rig.B));
			Assert.Throws<ObjectDisposedException>(() => rig.NewOperation().StartAsync(disposed, new Point(1, 1)));
		});
	}

	[Fact]
	public void DragUIOverride_keeps_its_values_and_Clear_restores_the_defaults()
	{
		var ui = (DragUIOverride)Activator.CreateInstance(typeof(DragUIOverride), true)!;
		ui.Caption = "x";
		ui.IsGlyphVisible = false;
		ui.Clear();
		Assert.Equal(string.Empty, ui.Caption);
		Assert.True(ui.IsGlyphVisible && ui.IsCaptionVisible && ui.IsContentVisible);
		Assert.Throws<ArgumentNullException>(() => ui.SetContentFromSoftwareBitmap(null!));
		var op = new DragOperation();
		Assert.Throws<ArgumentNullException>(() => op.SetDragUIContentFromSoftwareBitmap(null!));
		Assert.Equal(DragUIContentMode.Auto, op.DragUIContentMode);
	}
}
