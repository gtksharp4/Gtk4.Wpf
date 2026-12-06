using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Input;

/// <summary>
/// CRM's Cockpit: an Image whose MouseBinding (LeftClick) runs a command bound from the view model, and a TextBox
/// whose KeyBinding (Return) runs the search. As in WPF an InputBinding is a Freezable whose binding resolves
/// against the element holding it, a mouse press runs the matching MouseBinding on its route, and a single-line
/// TextBox raises KeyDown for Enter.
/// </summary>
public class InputBindingRuntimeTests : WpfGtkTestBase
{
	// Keyboard.Modifiers is process-wide and the raise seam of other suites leaves Control or Shift set (a key down
	// with no key up); a MouseGesture with no modifiers would then not match, so each test starts with none held.
	public InputBindingRuntimeTests() => Keyboard.Modifiers = ModifierKeys.None;

	sealed class Counter : ICommand
	{
		public int Runs;
		public object? Last;
		public event EventHandler? CanExecuteChanged { add { } remove { } }
		public bool CanExecute(object? parameter) => true;
		public void Execute(object? parameter)
		{
			Runs++;
			Last = parameter;
		}
	}

	sealed class ViewModel
	{
		public Counter Search { get; } = new Counter();
		public string Id => "42";
	}

	static MouseBinding Click(string path, MouseAction action = MouseAction.LeftClick)
	{
		var binding = new MouseBinding { Gesture = new MouseGesture(action) };
		BindingOperations.SetBinding(binding, InputBinding.CommandProperty, new Binding(path));
		return binding;
	}

	static void Press(UIElement element, int clickCount = 1)
	{
		element.RaiseMouseButton(MouseButton.Left, new Point(1, 1), clickCount, pressed: true);
		element.RaiseMouseButton(MouseButton.Left, new Point(1, 1), clickCount, pressed: false);
	}

	[Fact]
	public void A_bound_command_resolves_against_the_holding_element_and_follows_its_DataContext() => Run(() =>
	{
		var image = new Image();
		image.InputBindings.Add(Click("Search"));
		var first = new ViewModel();
		var second = new ViewModel();

		image.DataContext = first;
		Assert.Same(first.Search, image.InputBindings[0].Command);
		image.DataContext = second;
		Assert.Same(second.Search, image.InputBindings[0].Command);
	});

	[Fact]
	public void A_bound_command_inherits_the_DataContext_of_an_ancestor() => Run(() =>
	{
		var vm = new ViewModel();
		var image = new Image();
		var panel = new StackPanel { DataContext = vm };
		image.InputBindings.Add(Click("Search"));
		panel.Children.Add(image);

		Assert.Same(vm.Search, image.InputBindings[0].Command);
	});

	[Fact]
	public void A_RelativeSource_FindAncestor_command_finds_the_enclosing_UserControl() => Run(() =>
	{
		var vm = new ViewModel();
		var image = new Image { DataContext = "row item" };
		var binding = new MouseBinding { Gesture = new MouseGesture(MouseAction.LeftClick) };
		BindingOperations.SetBinding(binding, InputBinding.CommandProperty, new Binding("DataContext.Search")
		{
			RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(UserControl), 1),
		});
		image.InputBindings.Add(binding);
		var panel = new StackPanel();
		panel.Children.Add(image);
		var view = new UserControl { DataContext = vm, Content = panel };

		Assert.Same(vm.Search, binding.Command);
		Assert.NotNull(view);
	});

	// CRM's notes grid: a template column whose cell image opens the attachment through the view's command.
	[Fact]
	public void A_cell_template_image_runs_the_command_of_the_enclosing_UserControl_on_a_click() => Run(() =>
	{
		var vm = new ViewModel();
		var images = new System.Collections.Generic.List<Image>();
		var template = new DataTemplate
		{
			ItemFactory = item =>
			{
				var image = new Image { Width = 24, Height = 24, DataContext = item };
				var binding = new MouseBinding { Gesture = new MouseGesture(MouseAction.LeftClick) };
				BindingOperations.SetBinding(binding, InputBinding.CommandProperty, new Binding("DataContext.Search")
				{
					RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(UserControl), 1),
				});
				image.InputBindings.Add(binding);
				images.Add(image);
				return image;
			},
		};
		var grid = new DataGrid { ItemsSource = new[] { "note.pdf" } };
		grid.Columns.Add(new DataGridTemplateColumn { Header = " ", CellTemplate = template });
		var view = new UserControl { DataContext = vm, Content = grid };
		var win = new WpfWindow { Width = 300, Height = 200, Content = view };
		try
		{
			win.Show();
			Assert.True(GtkPump.Until(() => images.Count > 0 && images[^1].Widget.IsMapped), "no cell image");

			Press(images[^1]);

			Assert.Equal(1, vm.Search.Runs);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_bound_CommandParameter_is_passed_to_the_command() => Run(() =>
	{
		var vm = new ViewModel();
		var image = new Image { DataContext = vm };
		var binding = Click("Search");
		BindingOperations.SetBinding(binding, InputBinding.CommandParameterProperty, new Binding("Id"));
		image.InputBindings.Add(binding);

		Press(image);

		Assert.Equal(1, vm.Search.Runs);
		Assert.Equal("42", vm.Search.Last);
	});

	[Fact]
	public void A_left_press_runs_the_MouseBinding_and_handles_the_press() => Run(() =>
	{
		var vm = new ViewModel();
		var image = new Image { DataContext = vm };
		image.InputBindings.Add(Click("Search"));
		int leftDown = 0;
		image.MouseLeftButtonDown += (s, e) => leftDown++;

		Press(image);

		Assert.Equal(1, vm.Search.Runs);
		Assert.Equal(0, leftDown);
	});

	[Fact]
	public void A_press_on_a_child_runs_the_MouseBinding_of_an_ancestor() => Run(() =>
	{
		var vm = new ViewModel();
		var image = new Image();
		var panel = new StackPanel { DataContext = vm };
		panel.InputBindings.Add(Click("Search"));
		panel.Children.Add(image);

		Press(image);

		Assert.Equal(1, vm.Search.Runs);
	});

	[Fact]
	public void A_double_click_runs_LeftDoubleClick_and_a_right_press_runs_no_left_binding() => Run(() =>
	{
		var click = new ViewModel();
		var dbl = new ViewModel();
		var image = new Image();
		image.InputBindings.Add(new MouseBinding(click.Search, new MouseGesture(MouseAction.LeftClick)));
		image.InputBindings.Add(new MouseBinding(dbl.Search, new MouseGesture(MouseAction.LeftDoubleClick)));

		Press(image, 1);
		Press(image, 2);
		image.RaiseMouseButton(MouseButton.Right, new Point(1, 1), 1, pressed: true);
		image.RaiseMouseButton(MouseButton.Right, new Point(1, 1), 1, pressed: false);

		Assert.Equal(1, click.Search.Runs);
		Assert.Equal(1, dbl.Search.Runs);
	});

	[Fact]
	public void KeyBinding_and_MouseBinding_take_their_gesture_from_properties_as_XAML_sets_them() => Run(() =>
	{
		var key = new KeyBinding { Key = Key.Return };
		key.Modifiers = ModifierKeys.Control;
		var mouse = new MouseBinding { MouseAction = MouseAction.RightClick };

		Assert.Equal(Key.Return, key.KeyGesture!.Key);
		Assert.Equal(ModifierKeys.Control, key.KeyGesture.Modifiers);
		Assert.Equal(MouseAction.RightClick, mouse.MouseGesture!.MouseAction);
		Assert.Throws<ArgumentException>(() => key.Gesture = new MouseGesture(MouseAction.LeftClick));
	});

	[Fact]
	public void Removing_a_binding_from_the_element_detaches_it_from_the_DataContext() => Run(() =>
	{
		var vm = new ViewModel();
		var image = new Image { DataContext = vm };
		var binding = Click("Search");
		image.InputBindings.Add(binding);
		Assert.Same(vm.Search, binding.Command);

		image.InputBindings.Remove(binding);
		image.DataContext = new ViewModel();

		Assert.NotSame(((ViewModel)image.DataContext).Search, binding.Command);
	});

	[Fact]
	public void Enter_in_a_single_line_TextBox_runs_its_KeyBinding_once() => Run(() =>
	{
		var vm = new ViewModel();
		var box = new TextBox { DataContext = vm };
		var enter = new KeyBinding { Key = Key.Return };
		BindingOperations.SetBinding(enter, InputBinding.CommandProperty, new Binding("Search"));
		box.InputBindings.Add(enter);
		var win = new WpfWindow { Width = 300, Height = 200, Content = box };
		try
		{
			win.Show();
			Assert.True(GtkPump.Until(() => box.Widget.IsMapped), "never mapped");

			// The entry's capture controller raises it; the bubble controller then sees the same event.
			Assert.True(box.DispatchEnterBeforeWidget(0xff0d, 0, 1234));
			Assert.True(box.DispatchGtkKeyPressed(0xff0d, 0, 1234));
			Assert.Equal(1, vm.Search.Runs);

			Assert.True(box.DispatchEnterBeforeWidget(0xff8d, 0, 1240)); // keypad Enter, a new press
			Assert.Equal(2, vm.Search.Runs);
			Assert.False(box.DispatchEnterBeforeWidget(0x61, 0, 1250)); // 'a' is left to the entry
		}
		finally { win.Close(); }
	});
}
