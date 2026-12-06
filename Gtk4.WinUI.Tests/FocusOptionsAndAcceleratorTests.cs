using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.System;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>FindNextElementOptions, async moves, FocusManager events, ProcessKeyboardAccelerators, ManipulationStarting.</summary>
public class FocusOptionsAndAcceleratorTests : GtkTestBase
{
	static Button Named(string name) => new Button { Name = name };

	static void Release(UIElement? element) => element?.Peer.SetFocusedInternal(false);

	/// <summary>A 3 by 2 grid of buttons: a b c in the top row, d e f below.</summary>
	static (Grid Grid, Dictionary<string, Button> Cells) Cells()
	{
		var grid = new Grid();
		for (int i = 0; i < 3; i++)
			grid.ColumnDefinitions.Add(new ColumnDefinition());
		for (int i = 0; i < 2; i++)
			grid.RowDefinitions.Add(new RowDefinition());
		var cells = new Dictionary<string, Button>();
		foreach (var (name, row, column) in new[]
			{ ("a", 0, 0), ("b", 0, 1), ("c", 0, 2), ("d", 1, 0), ("e", 1, 1), ("f", 1, 2) })
		{
			var cell = Named(name);
			Grid.SetRow(cell, row);
			Grid.SetColumn(cell, column);
			grid.Children.Add(cell);
			cells[name] = cell;
		}
		return (grid, cells);
	}

	static Rect BoundsIn(UIElement element, UIElement root)
	{
		Assert.True(element.Peer.FocusWidget.ComputeBounds(root.Peer.Widget, out var b));
		return new Rect(b.X, b.Y, b.Width, b.Height);
	}

	static LayoutHarness Show(Grid grid, Dictionary<string, Button> cells)
	{
		var harness = new LayoutHarness(grid, 600, 200);
		Assert.True(LayoutHarness.Pump(() => cells["f"].Peer.ActualWidth > 0 && cells["f"].Peer.Widget.IsMapped));
		return harness;
	}

	[Fact]
	public void SearchRoot_limits_the_candidates_of_a_directional_search()
	{
		Run(() =>
		{
			var (grid, cells) = Cells();
			using var harness = Show(grid, cells);
			cells["a"].Focus(FocusState.Programmatic);
			Assert.Same(cells["b"], FocusManager.FindNextElement(FocusNavigationDirection.Right));
			var scope = new StackPanel();
			var only = new FindNextElementOptions { SearchRoot = scope };
			Assert.Null(FocusManager.FindNextElement(FocusNavigationDirection.Right, only));
			cells["a"].XYFocusRight = cells["f"];
			Assert.Same(cells["f"], FocusManager.FindNextElement(FocusNavigationDirection.Right));
			Assert.Null(FocusManager.FindNextElement(FocusNavigationDirection.Right, only));
			cells["a"].XYFocusRight = null!;
			Assert.False(FocusManager.TryMoveFocus(FocusNavigationDirection.Right, only));
			Assert.Same(cells["a"], FocusManager.GetFocusedElement());
			Release(cells["a"]);
		});
	}

	[Fact]
	public void SearchRoot_limits_Next_and_Previous_to_the_subtree()
	{
		Run(() =>
		{
			var root = new StackPanel();
			var a = Named("a");
			var inner = new StackPanel();
			var x = Named("x");
			var y = Named("y");
			inner.Children.Add(x);
			inner.Children.Add(y);
			root.Children.Add(a);
			root.Children.Add(inner);
			a.Focus(FocusState.Programmatic);
			var options = new FindNextElementOptions { SearchRoot = inner };
			Assert.Same(x, FocusManager.FindNextElement(FocusNavigationDirection.Next, options));
			Assert.Same(y, FocusManager.FindNextElement(FocusNavigationDirection.Previous, options));
			Assert.True(FocusManager.TryMoveFocus(FocusNavigationDirection.Next, options));
			Assert.Same(x, FocusManager.GetFocusedElement());
			Assert.Same(y, FocusManager.FindNextElement(FocusNavigationDirection.Next, options));
			Release(x);
		});
	}

	[Fact]
	public void HintRect_replaces_the_bounds_of_the_focused_element()
	{
		Run(() =>
		{
			var (grid, cells) = Cells();
			using var harness = Show(grid, cells);
			cells["a"].Focus(FocusState.Programmatic);
			var inside = BoundsIn(cells["e"], grid);
			var e = new Rect(inside.X, inside.Y, 10, 10);
			// A start rectangle inside e: moving right reaches f, not b.
			Assert.Same(cells["f"], FocusManager.FindNextFocusableElement(FocusNavigationDirection.Right, e));
			Assert.Same(cells["f"], FocusManager.FindNextElement(FocusNavigationDirection.Right,
				new FindNextElementOptions { HintRect = e }));
			Release(cells["a"]);
		});
	}

	[Fact]
	public void ExclusionRect_rules_out_the_candidates_it_covers()
	{
		Run(() =>
		{
			var (grid, cells) = Cells();
			using var harness = Show(grid, cells);
			cells["a"].Focus(FocusState.Programmatic);
			var bBounds = BoundsIn(cells["b"], grid);
			var options = new FindNextElementOptions { ExclusionRect = bBounds };
			Assert.Same(cells["c"], FocusManager.FindNextElement(FocusNavigationDirection.Right, options));
			Release(cells["a"]);
		});
	}

	[Fact]
	public void The_strategy_decides_between_a_diagonal_candidate_and_none()
	{
		Run(() =>
		{
			var grid = new Grid();
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.RowDefinitions.Add(new RowDefinition());
			grid.RowDefinitions.Add(new RowDefinition());
			var a = Named("a");
			var d = Named("d");
			Grid.SetRow(d, 1);
			Grid.SetColumn(d, 1);
			grid.Children.Add(a);
			grid.Children.Add(d);
			using var harness = new LayoutHarness(grid, 400, 200);
			Assert.True(LayoutHarness.Pump(() => d.Peer.ActualWidth > 0 && d.Peer.Widget.IsMapped));
			a.Focus(FocusState.Programmatic);
			FindNextElementOptions With(XYFocusNavigationStrategyOverride strategy) =>
				new FindNextElementOptions { XYFocusNavigationStrategyOverride = strategy };
			Assert.Null(FocusManager.FindNextElement(FocusNavigationDirection.Right,
				With(XYFocusNavigationStrategyOverride.Projection)));
			Assert.Same(d, FocusManager.FindNextElement(FocusNavigationDirection.Right,
				With(XYFocusNavigationStrategyOverride.NavigationDirectionDistance)));
			Assert.Same(d, FocusManager.FindNextElement(FocusNavigationDirection.Right,
				With(XYFocusNavigationStrategyOverride.RectilinearDistance)));
			Assert.Same(d, FocusManager.FindNextElement(FocusNavigationDirection.Right,
				With(XYFocusNavigationStrategyOverride.Auto)));
			a.XYFocusRightNavigationStrategy = XYFocusNavigationStrategy.Projection;
			Assert.Null(FocusManager.FindNextElement(FocusNavigationDirection.Right));
			Assert.Same(d, FocusManager.FindNextElement(FocusNavigationDirection.Right,
				With(XYFocusNavigationStrategyOverride.NavigationDirectionDistance)));
			Release(a);
		});
	}

	[Fact]
	public void Projection_prefers_the_aligned_element_over_a_closer_diagonal_one()
	{
		Run(() =>
		{
			var (grid, cells) = Cells();
			using var harness = Show(grid, cells);
			cells["d"].Focus(FocusState.Programmatic);
			// Up from d: a is directly above; b and c are not in its column.
			Assert.Same(cells["a"], FocusManager.FindNextElement(FocusNavigationDirection.Up));
			Assert.Same(cells["e"], FocusManager.FindNextElement(FocusNavigationDirection.Right,
				new FindNextElementOptions { XYFocusNavigationStrategyOverride = XYFocusNavigationStrategyOverride.Projection }));
			Release(cells["d"]);
		});
	}

	[Fact]
	public void TryMoveFocusAsync_and_TryFocusAsync_report_the_result()
	{
		Run(() =>
		{
			var (grid, cells) = Cells();
			using var harness = Show(grid, cells);
			var focus = FocusManager.TryFocusAsync(cells["a"], FocusState.Programmatic);
			Assert.True(focus.GetResults().Succeeded);
			Assert.Same(cells["a"], FocusManager.GetFocusedElement());
			var move = FocusManager.TryMoveFocusAsync(FocusNavigationDirection.Right);
			Assert.True(move.GetResults().Succeeded);
			Assert.Same(cells["b"], FocusManager.GetFocusedElement());
			var none = FocusManager.TryMoveFocusAsync(FocusNavigationDirection.Up,
				new FindNextElementOptions { SearchRoot = new StackPanel() });
			Assert.False(none.GetResults().Succeeded);
			Assert.False(FocusManager.TryFocusAsync(new StackPanel(), FocusState.Programmatic).GetResults().Succeeded);
			Assert.Throws<ArgumentNullException>(() => FocusManager.TryFocusAsync(null!, FocusState.Programmatic));
			Assert.Same(cells["b"], FocusManager.GetFocusedElement(harness.Window.Content.XamlRoot));
			Release(cells["b"]);
		});
	}

	[Fact]
	public void FocusManager_events_report_every_focus_change_and_can_cancel_or_redirect()
	{
		Run(() =>
		{
			var (grid, cells) = Cells();
			using var harness = Show(grid, cells);
			Release(FocusManager.GetFocusedElement() as UIElement);
			var log = new List<string>();
			EventHandler<GettingFocusEventArgs> getting = (s, e) =>
			{
				log.Add("getting " + ((FrameworkElement)e.NewFocusedElement).Name);
				if (((FrameworkElement)e.NewFocusedElement).Name == "c")
					e.TryCancel();
				else if (((FrameworkElement)e.NewFocusedElement).Name == "d")
					e.TrySetNewFocusedElement(cells["e"]);
			};
			EventHandler<FocusManagerGotFocusEventArgs> got = (s, e) =>
				log.Add("got " + ((FrameworkElement)e.NewFocusedElement).Name);
			EventHandler<FocusManagerLostFocusEventArgs> lost = (s, e) =>
				log.Add("lost " + ((FrameworkElement)e.OldFocusedElement).Name);
			FocusManager.GettingFocus += getting;
			FocusManager.GotFocus += got;
			FocusManager.LostFocus += lost;
			try
			{
				cells["a"].Focus(FocusState.Programmatic);
				Assert.Equal(new[] { "getting a", "got a" }, log);
				log.Clear();
				cells["c"].Focus(FocusState.Programmatic);
				Assert.Same(cells["a"], FocusManager.GetFocusedElement());
				Assert.Equal(new[] { "getting c" }, log);
				log.Clear();
				cells["d"].Focus(FocusState.Programmatic);
				Assert.Same(cells["e"], FocusManager.GetFocusedElement());
				Assert.Contains("getting d", log);
				Assert.Contains("lost a", log);
				Assert.Contains("got e", log);
			}
			finally
			{
				FocusManager.GettingFocus -= getting;
				FocusManager.GotFocus -= got;
				FocusManager.LostFocus -= lost;
				Release(cells["e"]);
				Release(cells["a"]);
			}
		});
	}

	sealed class Probe : Button
	{
		public List<string> Log = new List<string>();

		protected override void OnKeyboardAcceleratorInvoked(KeyboardAcceleratorInvokedEventArgs args)
		{
			Log.Add("on-invoked");
			args.Handled = true;
		}

		protected override void OnProcessKeyboardAccelerators(ProcessKeyboardAcceleratorEventArgs args) =>
			Log.Add("on-process " + args.Key);
	}

	[Fact]
	public void ProcessKeyboardAccelerators_runs_from_the_source_up_and_a_handler_can_stop_the_accelerators()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			var root = new StackPanel();
			var inner = new StackPanel();
			var source = new Button();
			var target = new Button();
			var log = new List<string>();
			inner.Children.Add(source);
			root.Children.Add(inner);
			root.Children.Add(target);
			window.Content = root;
			var accelerator = new KeyboardAccelerator { Key = VirtualKey.F7, Modifiers = VirtualKeyModifiers.Control };
			accelerator.Invoked += (s, e) => log.Add("invoked");
			target.KeyboardAccelerators.Add(accelerator);
			source.ProcessKeyboardAccelerators += (s, e) => log.Add("source " + e.Key + " " + e.Modifiers);
			inner.ProcessKeyboardAccelerators += (s, e) => log.Add("inner");
			bool stop = false;
			root.ProcessKeyboardAccelerators += (s, e) =>
			{
				log.Add("root");
				e.Handled = stop;
			};
			source.Focus(FocusState.Programmatic);
			source.Peer.RaiseKeyDownForTest(WpfInput.Key.F7, WpfInput.ModifierKeys.Control);
			Assert.Equal(new[] { "source F7 Control", "inner", "root", "invoked" }, log);
			log.Clear();
			stop = true;
			source.Peer.RaiseKeyDownForTest(WpfInput.Key.F7, WpfInput.ModifierKeys.Control);
			Assert.Equal(new[] { "source F7 Control", "inner", "root" }, log);
			WpfInput.Keyboard.Modifiers = WpfInput.ModifierKeys.None;
			Release(source);
		});
	}

	[Fact]
	public void TryInvokeKeyboardAccelerator_runs_the_accelerators_below_the_element()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			var root = new StackPanel();
			var button = new Button();
			int clicks = 0;
			button.Click += (s, e) => clicks++;
			button.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F9 });
			root.Children.Add(button);
			window.Content = root;
			var args = new ProcessKeyboardAcceleratorEventArgs(VirtualKey.F9, VirtualKeyModifiers.None);
			root.TryInvokeKeyboardAccelerator(args);
			Assert.True(args.Handled);
			Assert.Equal(1, clicks);
			var miss = new ProcessKeyboardAcceleratorEventArgs(VirtualKey.F10, VirtualKeyModifiers.None);
			root.TryInvokeKeyboardAccelerator(miss);
			Assert.False(miss.Handled);
			Assert.Throws<ArgumentNullException>(() => root.TryInvokeKeyboardAccelerator(null!));
		});
	}

	[Fact]
	public void OnProcessKeyboardAccelerators_and_OnKeyboardAcceleratorInvoked_run_on_the_element()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			var probe = new Probe();
			int clicks = 0;
			probe.Click += (s, e) => clicks++;
			probe.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F8 });
			window.Content = probe;
			probe.Focus(FocusState.Programmatic);
			probe.Peer.RaiseKeyDownForTest(WpfInput.Key.F8);
			Assert.Equal(new[] { "on-process F8", "on-invoked" }, probe.Log);
			Assert.Equal(0, clicks);
			Release(probe);
		});
	}

	[Fact]
	public void ManipulationStarting_can_enable_a_manipulation_by_changing_the_mode()
	{
		Run(() =>
		{
			var rect = new Rectangle { ManipulationMode = ManipulationModes.TranslateX };
			var log = new List<string>();
			rect.ManipulationStarting += (s, e) =>
			{
				log.Add("starting " + e.Mode);
				Assert.Same(rect, e.Container);
				e.Mode = ManipulationModes.TranslateX | ManipulationModes.TranslateY;
			};
			rect.ManipulationStarted += (s, e) => log.Add("started");
			rect.ManipulationCompleted += (s, e) => log.Add("completed");
			rect.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(5, 5), 1, true);
			rect.Peer.RaiseMouseMove(new Wpf.Point(30, 5));
			rect.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(30, 5), 1, false);
			Assert.Equal(new[] { "starting TranslateX", "started", "completed" }, log);
		});
	}

	[Fact]
	public void A_System_element_raises_no_ManipulationStarting_and_starts_nothing()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			var log = new List<string>();
			rect.ManipulationStarting += (s, e) => log.Add("starting");
			rect.ManipulationStarted += (s, e) => log.Add("started");
			rect.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(5, 5), 1, true);
			rect.Peer.RaiseMouseMove(new Wpf.Point(30, 5));
			rect.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(30, 5), 1, false);
			Assert.Empty(log);
			var pivot = new ManipulationPivot(new Point(1, 2), 3);
			Assert.Equal(new Point(1, 2), pivot.Center);
			Assert.Equal(3, pivot.Radius);
			Assert.Null(new ManipulationStartingRoutedEventArgs().Pivot);
		});
	}
}
