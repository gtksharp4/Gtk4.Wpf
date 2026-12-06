using System.Collections.Generic;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;
using Windows.ApplicationModel.DataTransfer.DragDrop;
using Windows.Foundation;
using Xunit;
using Windows.UI;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// Drag and drop inside the app, ContextRequested and the Preview key events. The drag is driven through the
/// session seam (no real mouse); the targets are found by hit testing a real window.
/// </summary>
public class DragAndContextTests : GtkTestBase
{
	sealed class Rig : System.IDisposable
	{
		public readonly Border Source = Box();
		public readonly Border Target = Box();
		public readonly Border Other = Box();
		public readonly LayoutHarness Harness;

		public Rig()
		{
			var row = new StackPanel { Orientation = Orientation.Horizontal };
			row.Children.Add(Source);
			row.Children.Add(Target);
			row.Children.Add(Other);
			Harness = new LayoutHarness(row, 400, 100);
		}

		public Point Centre(UIElement e)
		{
			var r = Harness.Allocation(e);
			return new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
		}

		public void Dispose() => Harness.Dispose();

		static Border Box() => new Border
		{
			Width = 100, Height = 100, Background = new SolidColorBrush(Color.FromArgb(255, 10, 120, 200)),
		};
	}

	static DragSession Begin(Rig rig, out DragStartingEventArgs? starting, bool text = true)
	{
		DragStartingEventArgs? seen = null;
		rig.Source.DragStarting += (s, e) =>
		{
			seen = e;
			if (text)
				e.Data.SetText("payload");
		};
		var session = rig.Source.BeginDrag(rig.Centre(rig.Source));
		starting = seen;
		return session;
	}

	[Fact]
	public void CanDrag_round_trips_and_defaults_to_false()
	{
		Run(() =>
		{
			var e = new Border();
			Assert.False(e.CanDrag);
			e.CanDrag = true;
			Assert.True(e.CanDrag);
			Assert.False(UIElement.CanDragProperty == null);
		});
	}

	[Fact]
	public void A_drag_raises_Enter_Over_Drop_on_the_target_and_DropCompleted_on_the_source()
	{
		Run(() =>
		{
			using var rig = new Rig();
			var log = new List<string>();
			rig.Target.AllowDrop = true;
			rig.Target.DragEnter += (s, e) => { log.Add("enter"); e.AcceptedOperation = DataPackageOperation.Copy; };
			rig.Target.DragOver += (s, e) => { log.Add("over"); e.AcceptedOperation = DataPackageOperation.Copy; };
			rig.Target.DragLeave += (s, e) => log.Add("leave");
			string? text = null;
			rig.Target.Drop += (s, e) =>
			{
				log.Add("drop");
				text = e.DataView.GetTextAsync().GetResults();
				e.AcceptedOperation = DataPackageOperation.Copy;
			};
			var completed = DataPackageOperation.Link;
			rig.Source.DropCompleted += (s, e) => { log.Add("completed"); completed = e.DropResult; };
			var session = Begin(rig, out var starting);
			Assert.NotNull(starting);
			Assert.Null(text);
			session.Move(rig.Centre(rig.Target), DragDropModifiers.LeftButton);
			session.Release(rig.Centre(rig.Target), DragDropModifiers.LeftButton);
			Assert.Equal(new[] { "enter", "over", "over", "drop", "completed" }, log);
			Assert.Equal(DataPackageOperation.Copy, completed);
			Assert.Equal("payload", text);
			Assert.True(session.Task.IsCompleted);
			Assert.Equal(DataPackageOperation.Copy, session.Task.Result);
		});
	}

	[Fact]
	public void Moving_between_targets_raises_Leave_and_Enter_and_a_non_accepting_target_gets_no_Drop()
	{
		Run(() =>
		{
			using var rig = new Rig();
			var log = new List<string>();
			rig.Target.AllowDrop = true;
			rig.Other.AllowDrop = true;
			rig.Target.DragEnter += (s, e) => { log.Add("t.enter"); e.AcceptedOperation = DataPackageOperation.Copy; };
			rig.Target.DragLeave += (s, e) => log.Add("t.leave");
			rig.Other.DragEnter += (s, e) => log.Add("o.enter");
			rig.Other.Drop += (s, e) => log.Add("o.drop");
			var session = Begin(rig, out _);
			session.Move(rig.Centre(rig.Target), DragDropModifiers.LeftButton);
			session.Move(rig.Centre(rig.Other), DragDropModifiers.LeftButton);
			session.Release(rig.Centre(rig.Other), DragDropModifiers.LeftButton);
			Assert.Equal(new[] { "t.enter", "t.leave", "o.enter" }, log);
			Assert.Equal(DataPackageOperation.None, session.Task.Result);
		});
	}

	[Fact]
	public void Elements_without_AllowDrop_are_not_targets_and_DragStarting_Cancel_stops_the_drag()
	{
		Run(() =>
		{
			using var rig = new Rig();
			int enters = 0;
			rig.Target.DragEnter += (s, e) => enters++;
			var session = Begin(rig, out _);
			session.Move(rig.Centre(rig.Target), DragDropModifiers.LeftButton);
			session.Release(rig.Centre(rig.Target), DragDropModifiers.LeftButton);
			Assert.Equal(0, enters);

			var cancelled = new Border();
			cancelled.DragStarting += (s, e) => e.Cancel = true;
			bool done = false;
			cancelled.DropCompleted += (s, e) => done = true;
			var second = cancelled.BeginDrag(default);
			Assert.True(second.Task.IsCompleted);
			Assert.Equal(DataPackageOperation.None, second.Task.Result);
			Assert.True(done);
		});
	}

	[Fact]
	public void StartDragAsync_completes_with_the_drop_result_and_a_deferral_holds_the_drop_back()
	{
		Run(() =>
		{
			using var rig = new Rig();
			rig.Target.AllowDrop = true;
			rig.Target.DragOver += (s, e) => e.AcceptedOperation = DataPackageOperation.Move;
			DragOperationDeferral? deferral = null;
			rig.Target.Drop += (s, e) =>
			{
				deferral = e.GetDeferral();
				e.AcceptedOperation = DataPackageOperation.Move;
			};
			rig.Source.DragStarting += (s, e) => e.Data.SetText("x");
			var op = rig.Source.StartDragAsync(Pointer(rig.Centre(rig.Source)));
			var session = rig.Source.ActiveDrag!;
			Assert.NotNull(session);
			session.Release(rig.Centre(rig.Target), DragDropModifiers.LeftButton);
			Assert.False(session.Task.IsCompleted);
			deferral!.Complete();
			Assert.True(session.Task.IsCompleted);
			Assert.Equal(DataPackageOperation.Move, op.GetResults());
			Assert.Null(rig.Source.ActiveDrag);
		});
	}


	[Fact]
	public void StartDragAsync_without_CanDrag_is_driven_by_the_peer_mouse_events_and_completes()
	{
		Run(() =>
		{
			using var rig = new Rig();
			Assert.False(rig.Source.CanDrag);
			rig.Target.AllowDrop = true;
			var log = new List<string>();
			rig.Target.DragOver += (s, e) => { log.Add("over"); e.AcceptedOperation = DataPackageOperation.Copy; };
			rig.Target.Drop += (s, e) => { log.Add("drop"); e.AcceptedOperation = DataPackageOperation.Copy; };
			DataPackageOperation completed = DataPackageOperation.None;
			rig.Source.DropCompleted += (s, e) => completed = e.DropResult;
			rig.Source.DragStarting += (s, e) => e.Data.SetText("x");
			var op = rig.Source.StartDragAsync(Pointer(rig.Centre(rig.Source)));
			Assert.NotNull(rig.Source.ActiveDrag);
			var inTarget = new Wpf.Point(rig.Centre(rig.Target).X, 50);
			rig.Source.Peer.RaiseMouseMove(inTarget);
			rig.Source.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, inTarget, 1, false);
			Assert.Equal(new[] { "over", "over", "drop" }, log);
			Assert.Equal(DataPackageOperation.Copy, completed);
			Assert.Equal(DataPackageOperation.Copy, op.GetResults());
			Assert.Null(rig.Source.ActiveDrag);
			rig.Source.Peer.RaiseMouseMove(inTarget);
			Assert.Equal(3, log.Count);
		});
	}

	[Fact]
	public void A_drag_event_bubbles_to_outer_targets_until_Handled_and_they_share_the_arguments()
	{
		Run(() =>
		{
			var inner = new Border { Width = 100, Height = 100, AllowDrop = true,
				Background = new SolidColorBrush(Color.FromArgb(255, 1, 2, 3)) };
			var outer = new Border { Child = inner, AllowDrop = true, Width = 100, Height = 100 };
			var source = new Border { Width = 100, Height = 100 };
			var row = new StackPanel { Orientation = Orientation.Horizontal };
			row.Children.Add(source);
			row.Children.Add(outer);
			using var harness = new LayoutHarness(row, 300, 100);
			var r = harness.Allocation(inner);
			var host = new Point(r.X + 50, r.Y + 50);
			object? innerOriginal = null;
			DataPackageOperation outerSaw = DataPackageOperation.None;
			object? outerOriginal = null;
			inner.DragOver += (s, e) =>
			{
				innerOriginal = e.OriginalSource;
				e.AcceptedOperation = DataPackageOperation.Copy;
			};
			outer.DragOver += (s, e) => { outerSaw = e.AcceptedOperation; outerOriginal = e.OriginalSource; };
			var session = source.BeginDrag(host);
			session.Move(host, DragDropModifiers.LeftButton);
			Assert.Equal(DataPackageOperation.Copy, outerSaw);
			Assert.Same(inner, innerOriginal);
			Assert.Same(inner, outerOriginal);
			Assert.Equal(DataPackageOperation.Copy, session.Accepted);

			outerSaw = DataPackageOperation.None;
			inner.DragOver += (s, e) => e.Handled = true;
			session.Move(host, DragDropModifiers.LeftButton);
			Assert.Equal(DataPackageOperation.None, outerSaw);
			session.Cancel(default, DragDropModifiers.None);
		});
	}
	[Fact]
	public void AcceptedOperation_is_limited_to_the_allowed_operations_and_DragEventArgs_carry_position_and_data()
	{
		Run(() =>
		{
			using var rig = new Rig();
			rig.Target.AllowDrop = true;
			Point? local = null;
			DataPackageOperation allowed = DataPackageOperation.None;
			rig.Target.DragOver += (s, e) =>
			{
				local = e.GetPosition(rig.Target);
				allowed = e.AllowedOperations;
				e.AcceptedOperation = DataPackageOperation.Move;
				e.DragUIOverride.Caption = "Move here";
			};
			rig.Source.DragStarting += (s, e) =>
			{
				e.AllowedOperations = DataPackageOperation.Copy;
				e.Data.SetText("x");
			};
			var session = rig.Source.BeginDrag(rig.Centre(rig.Source));
			session.Move(rig.Centre(rig.Target), DragDropModifiers.LeftButton);
			Assert.Equal(DataPackageOperation.Copy, allowed);
			Assert.Equal(DataPackageOperation.None, session.Accepted);
			Assert.Equal(50, local!.Value.X, 1);
			Assert.Equal(50, local.Value.Y, 1);
			session.Cancel(default, DragDropModifiers.None);
		});
	}

	[Fact]
	public void ContextRequested_is_raised_on_a_right_tap_and_Handled_keeps_the_ContextFlyout_closed()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new Flyout { Content = new Border { Width = 40, Height = 20 } };
			h.Target.ContextFlyout = flyout;
			int requests = 0;
			Point position = default;
			bool hasPosition = false;
			h.Target.ContextRequested += (s, e) =>
			{
				requests++;
				hasPosition = e.TryGetPosition(h.Target, out position);
				e.Handled = true;
			};
			var point = new Wpf.Point(7, 9);
			h.Target.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, true);
			h.Target.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, false);
			Assert.Equal(1, requests);
			Assert.True(hasPosition);
			Assert.Equal(7, position.X, 1);
			Assert.Equal(9, position.Y, 1);
			Assert.False(flyout.IsOpen);
		});
	}

	[Fact]
	public void An_unhandled_ContextRequested_still_opens_the_ContextFlyout_once()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new Flyout { Content = new Border { Width = 40, Height = 20 } };
			int requests = 0;
			h.Target.ContextRequested += (s, e) => requests++;
			h.Target.ContextFlyout = flyout;
			var point = new Wpf.Point(7, 9);
			h.Target.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, true);
			h.Target.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, false);
			Assert.Equal(1, requests);
			Assert.True(flyout.IsOpen);
			flyout.Hide();
		});
	}

	[Fact]
	public void The_Menu_key_raises_ContextRequested_without_a_position()
	{
		Run(() =>
		{
			var e = new Border();
			bool? hasPosition = null;
			e.ContextRequested += (s, a) => hasPosition = a.TryGetPosition(e, out _);
			e.Peer.RaiseKeyDownForTest(WpfInput.Key.Apps);
			Assert.False(hasPosition);
		});
	}

	[Fact]
	public void PreviewKeyDown_and_PreviewKeyUp_are_raised_before_the_key_events_and_can_handle()
	{
		Run(() =>
		{
			var e = new Border();
			var log = new List<string>();
			e.PreviewKeyDown += (s, a) => log.Add("pdown:" + a.Key);
			e.KeyDown += (s, a) => log.Add("down");
			e.PreviewKeyUp += (s, a) => log.Add("pup");
			e.Peer.RaiseKeyDownForTest(WpfInput.Key.B);
			e.Peer.RaiseKeyUpForTest(WpfInput.Key.B);
			Assert.Equal(new[] { "pdown:B", "down", "pup" }, log);
			e.PreviewKeyDown += (s, a) => a.Handled = true;
			log.Clear();
			e.Peer.RaiseKeyDownForTest(WpfInput.Key.C);
			Assert.Equal(new[] { "pdown:C" }, log);
		});
	}

	static PointerPoint Pointer(Point p) => PointerPointFactory(p);

	static PointerPoint PointerPointFactory(Point p) =>
		(PointerPoint)System.Activator.CreateInstance(typeof(PointerPoint),
			System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public,
			null, new object?[] { p, null, true, 0u }, null)!;

	[Fact]
	public void A_handledEventsToo_handler_of_an_ancestor_still_gets_ContextRequested_that_a_descendant_handled()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			int requests = 0, ancestorPlain = 0, ancestorHandledToo = 0;
			bool sawHandled = false;
			h.Target.ContextRequested += (s, e) =>
			{
				requests++;
				e.Handled = true;
			};
			h.Root.ContextRequested += (s, e) => ancestorPlain++;
			h.Root.AddHandler(UIElement.ContextRequestedEvent,
				new TypedEventHandler<UIElement, ContextRequestedEventArgs>((s, e) =>
				{
					ancestorHandledToo++;
					sawHandled = e.Handled;
				}), true);
			var point = new Wpf.Point(7, 9);
			h.Target.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, true);
			h.Target.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, false);
			Assert.Equal(1, requests);
			Assert.Equal(0, ancestorPlain);
			Assert.Equal(1, ancestorHandledToo);
			Assert.True(sawHandled);
		});
	}
}
