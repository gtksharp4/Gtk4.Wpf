using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>FrameworkElement.Triggers: EventTrigger on Loaded running BeginStoryboard, in code and in compiled XAML.</summary>
public class TriggerTests : GtkTestBase
{
	static RoutedEvent Loaded => (RoutedEvent)XamlBindingHelper.ConvertValue(typeof(RoutedEvent), "Loaded");

	static Storyboard OpacityBoard(string target, double to)
	{
		var animation = new DoubleAnimation { To = to, Duration = new Duration(TimeSpan.Zero) };
		Storyboard.SetTargetName(animation, target);
		Storyboard.SetTargetProperty(animation, "Opacity");
		var board = new Storyboard();
		board.Children.Add(animation);
		return board;
	}

	static void Show(Window window, FrameworkElement content)
	{
		window.Content = content;
		window.Activate();
		Assert.True(Pump(() => content.Peer.IsLoaded), "The content was not loaded.");
	}

	[Fact]
	public void The_Loaded_name_converts_to_one_RoutedEvent_with_or_without_its_owner()
	{
		Run(() =>
		{
			var plain = Loaded;
			Assert.Same(plain, XamlBindingHelper.ConvertValue(typeof(RoutedEvent), "FrameworkElement.Loaded"));
			Assert.Same(UIElement.TappedEvent, XamlBindingHelper.ConvertValue(typeof(RoutedEvent), "UIElement.Tapped"));
			Assert.Throws<XamlParseException>(() => XamlBindingHelper.ConvertValue(typeof(RoutedEvent), "NoSuchEvent"));
		});
	}

	[Fact]
	public void Only_the_Loaded_event_is_accepted_by_an_EventTrigger()
	{
		Run(() =>
		{
			var trigger = new EventTrigger();
			Assert.Null(trigger.RoutedEvent);
			trigger.RoutedEvent = Loaded;
			Assert.Same(Loaded, trigger.RoutedEvent);
			var e = Assert.Throws<ArgumentException>(() => trigger.RoutedEvent = UIElement.TappedEvent);
			Assert.Contains("Loaded", e.Message);
			Assert.Same(Loaded, trigger.RoutedEvent);
		});
	}

	[Fact]
	public void A_Loaded_EventTrigger_begins_its_storyboard_when_the_element_loads()
	{
		Run(() =>
		{
			var window = new Window();
			try
			{
				var grid = new Grid();
				var target = new Border { Name = "Target", Width = 20, Height = 20 };
				grid.Children.Add(target);
				var begin = new BeginStoryboard { Storyboard = OpacityBoard("Target", 0.25) };
				var trigger = new EventTrigger { RoutedEvent = Loaded };
				trigger.Actions.Add(begin);
				grid.Triggers.Add(trigger);
				Assert.Equal(1.0, target.Opacity);
				Show(window, grid);
				Assert.True(Pump(() => Math.Abs(target.Opacity - 0.25) < 0.001), "Opacity is " + target.Opacity);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_actions_of_a_trigger_run_in_order_and_each_load_runs_them()
	{
		Run(() =>
		{
			var window = new Window();
			try
			{
				var grid = new Grid();
				var target = new Border { Name = "Target", Width = 20, Height = 20 };
				grid.Children.Add(target);
				var trigger = new EventTrigger { RoutedEvent = Loaded };
				trigger.Actions.Add(new BeginStoryboard { Storyboard = OpacityBoard("Target", 0.5) });
				trigger.Actions.Add(new BeginStoryboard { Storyboard = OpacityBoard("Target", 0.75) });
				grid.Triggers.Add(trigger);
				Show(window, grid);
				Assert.True(Pump(() => Math.Abs(target.Opacity - 0.75) < 0.001), "Opacity is " + target.Opacity);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void A_removed_trigger_does_not_run()
	{
		Run(() =>
		{
			var window = new Window();
			try
			{
				var grid = new Grid();
				var target = new Border { Name = "Target", Width = 20, Height = 20 };
				grid.Children.Add(target);
				var trigger = new EventTrigger { RoutedEvent = Loaded };
				trigger.Actions.Add(new BeginStoryboard { Storyboard = OpacityBoard("Target", 0.1) });
				grid.Triggers.Add(trigger);
				Assert.Single(grid.Triggers);
				Assert.True(grid.Triggers.Remove(trigger));
				Assert.Empty(grid.Triggers);
				bool loaded = false;
				grid.Loaded += (s, e) => loaded = true;
				Show(window, grid);
				Assert.True(Pump(() => loaded));
				Assert.Equal(1.0, target.Opacity);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_trigger_collections_check_their_items_and_behave_as_lists()
	{
		Run(() =>
		{
			var grid = new Grid();
			Assert.Throws<ArgumentNullException>(() => grid.Triggers.Add(null!));
			var actions = new TriggerActionCollection();
			Assert.Throws<ArgumentNullException>(() => actions.Add(null!));
			var a = new BeginStoryboard();
			var b = new BeginStoryboard();
			actions.Add(a);
			actions.Insert(0, b);
			Assert.Equal(0, actions.IndexOf(b));
			Assert.True(actions.Contains(a));
			actions.RemoveAt(0);
			Assert.Equal(new TriggerAction[] { a }, actions);
			Assert.False(actions.IsReadOnly);
			Assert.Same(grid.Triggers, grid.Triggers);
		});
	}

	const string PageCode = @"
using Microsoft.UI.Xaml.Controls;
namespace GenApp
{
	public partial class Sample : Page
	{
		public Sample() { InitializeComponent(); }
	}
}";

	[Fact]
	public void A_Loaded_trigger_declared_in_XAML_animates_a_named_element()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(@"
<Grid>
  <Grid.Triggers>
    <EventTrigger RoutedEvent=""Loaded"">
      <BeginStoryboard>
        <Storyboard>
          <DoubleAnimation Storyboard.TargetName=""Box"" Storyboard.TargetProperty=""Opacity"" To=""0.3"" Duration=""0:0:0""/>
        </Storyboard>
      </BeginStoryboard>
    </EventTrigger>
  </Grid.Triggers>
  <Border x:Name=""Box"" Width=""20"" Height=""20""/>
</Grid>"), PageCode);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var window = new Window();
			try
			{
				var box = (Border)page.FindName("Box");
				Show(window, page);
				Assert.True(Pump(() => Math.Abs(box.Opacity - 0.3) < 0.001), "Opacity is " + box.Opacity);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void A_Loaded_trigger_on_the_Page_itself_is_declared_through_Page_Triggers()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(@"
<Page.Triggers>
  <EventTrigger RoutedEvent=""FrameworkElement.Loaded"">
    <BeginStoryboard>
      <Storyboard>
        <DoubleAnimation Storyboard.TargetName=""Box"" Storyboard.TargetProperty=""Opacity"" To=""0.6"" Duration=""0:0:0""/>
      </Storyboard>
    </BeginStoryboard>
  </EventTrigger>
</Page.Triggers>
<Border x:Name=""Box"" Width=""20"" Height=""20""/>"), PageCode);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var window = new Window();
			try
			{
				var box = (Border)page.FindName("Box");
				Show(window, page);
				Assert.True(Pump(() => Math.Abs(box.Opacity - 0.6) < 0.001), "Opacity is " + box.Opacity);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void Names_resolve_in_the_scope_that_holds_the_trigger_not_the_first_match_in_the_window()
	{
		Run(() =>
		{
			var window = new Window();
			try
			{
				var targets = new Border[2];
				var root = new StackPanel();
				for (int i = 0; i < 2; i++)
				{
					var grid = new Grid();
					targets[i] = new Border { Name = "Target", Width = 20, Height = 20 };
					grid.Children.Add(targets[i]);
					var trigger = new EventTrigger { RoutedEvent = Loaded };
					trigger.Actions.Add(new BeginStoryboard { Storyboard = OpacityBoard("Target", 0.25) });
					grid.Triggers.Add(trigger);
					root.Children.Add(grid);
				}
				Show(window, root);
				Assert.True(
					Pump(() => Math.Abs(targets[0].Opacity - 0.25) < 0.001 && Math.Abs(targets[1].Opacity - 0.25) < 0.001),
					"Opacities are " + targets[0].Opacity + " and " + targets[1].Opacity);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void A_trigger_added_to_a_second_element_leaves_the_first_one()
	{
		Run(() =>
		{
			var window = new Window();
			try
			{
				var first = new Border { Name = "Target", Width = 20, Height = 20 };
				var second = new Border { Name = "Target", Width = 20, Height = 20 };
				var firstHost = new Grid();
				firstHost.Children.Add(first);
				var secondHost = new Grid();
				secondHost.Children.Add(second);
				var trigger = new EventTrigger { RoutedEvent = Loaded };
				trigger.Actions.Add(new BeginStoryboard { Storyboard = OpacityBoard("Target", 0.25) });
				firstHost.Triggers.Add(trigger);
				secondHost.Triggers.Add(trigger);
				Show(window, new StackPanel { Children = { firstHost, secondHost } });
				Assert.True(Pump(() => Math.Abs(second.Opacity - 0.25) < 0.001), "Second is " + second.Opacity);
				// The first host's Loaded did not run the trigger: only the host that owns it does.
				Assert.Equal(1.0, first.Opacity);
			}
			finally { window.Close(); }
		});
	}
}
