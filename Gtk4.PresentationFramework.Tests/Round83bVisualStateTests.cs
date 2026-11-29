using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media.Animation;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>Round 83 (lane b): VisualStateManager in runtime XAML, on template roots, and its transitions.</summary>
public class Round83bVisualStateTests : WpfGtkTestBase
{
	const string Ns = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' "
		+ "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";

	const string GroupsXaml = "<Grid " + Ns + ">"
		+ "<VisualStateManager.VisualStateGroups>"
		+ "<VisualStateGroup x:Name='CommonStates'>"
		+ "<VisualState x:Name='A'><Storyboard>"
		+ "<DoubleAnimation Storyboard.TargetProperty='Opacity' To='0.5' Duration='0:0:1'/>"
		+ "</Storyboard></VisualState>"
		+ "<VisualState x:Name='B'/>"
		+ "<VisualStateGroup.Transitions><VisualTransition From='A' To='B' GeneratedDuration='0:0:0.2'/>"
		+ "</VisualStateGroup.Transitions>"
		+ "</VisualStateGroup>"
		+ "</VisualStateManager.VisualStateGroups></Grid>";

	[Fact]
	public void Runtime_xaml_fills_VisualStateGroups_states_and_transitions() => Run(() =>
	{
		var grid = (Grid)XamlReader.Parse(GroupsXaml);
		var groups = VisualStateManager.GetVisualStateGroups(grid);
		var group = Assert.Single(groups);
		Assert.Equal("CommonStates", group.Name);
		Assert.Equal(2, group.States.Count);
		Assert.Equal("A", group.States[0].Name);
		Assert.NotNull(group.States[0].Storyboard);
		var transition = Assert.Single(group.Transitions);
		Assert.Equal("A", transition.From);
		Assert.Equal("B", transition.To);
		Assert.Equal(TimeSpan.FromSeconds(0.2), transition.GeneratedDuration.TimeSpan);
	});

	[Fact]
	public void GoToElementState_works_on_a_plain_FrameworkElement() => Run(() =>
	{
		var grid = (Grid)XamlReader.Parse(GroupsXaml);
		var group = VisualStateManager.GetVisualStateGroups(grid)[0];
		var seen = new List<string>();
		group.CurrentStateChanging += (_, e) => seen.Add("changing:" + e.NewState.Name);
		group.CurrentStateChanged += (_, e) => seen.Add("changed:" + e.NewState.Name);
		Assert.True(VisualStateManager.GoToElementState(grid, "B", false));
		Assert.Equal("B", group.CurrentState!.Name);
		Assert.Equal(new[] { "changing:B", "changed:B" }, seen);
		Assert.False(VisualStateManager.GoToElementState(grid, "Nope", false));
	});

	const string TemplateXaml = "<ControlTemplate " + Ns + " TargetType='Button'>"
		+ "<Grid x:Name='Root'>"
		+ "<VisualStateManager.VisualStateGroups>"
		+ "<VisualStateGroup x:Name='CommonStates'>"
		+ "<VisualState x:Name='Normal'/>"
		+ "<VisualState x:Name='Dim'><Storyboard>"
		+ "<DoubleAnimation Storyboard.TargetName='Part' Storyboard.TargetProperty='Opacity' To='0.25' Duration='0:0:1'/>"
		+ "</Storyboard></VisualState>"
		+ "</VisualStateGroup></VisualStateManager.VisualStateGroups>"
		+ "<Border x:Name='Part' Opacity='1'/>"
		+ "</Grid></ControlTemplate>";

	static Button Templated() => new Button { Template = (ControlTemplate)XamlReader.Parse(TemplateXaml) };

	[Fact]
	public void GoToState_finds_the_groups_on_the_template_root_and_raises_both_events() => Run(() =>
	{
		var button = Templated();
		var root = (FrameworkElement)button.Template!.FindName("Root", button)!;
		var group = VisualStateManager.GetVisualStateGroups(root)[0];
		VisualStateChangedEventArgs? changing = null, changed = null;
		group.CurrentStateChanging += (_, e) => changing = e;
		group.CurrentStateChanged += (_, e) => changed = e;

		Assert.True(VisualStateManager.GoToState(button, "Normal", false));
		Assert.True(VisualStateManager.GoToState(button, "Dim", false));

		Assert.Equal("Dim", group.CurrentState!.Name);
		Assert.Equal("Normal", changing!.OldState!.Name);
		Assert.Equal("Dim", changing.NewState.Name);
		Assert.Equal("Normal", changed!.OldState!.Name);
		Assert.Equal("Dim", changed.NewState.Name);
		Assert.Same(button, changed.Control);
		Assert.False(VisualStateManager.GoToState(button, "Unknown", false));
	});

	[Fact]
	public void The_state_storyboard_animates_a_named_template_part_even_without_transitions() => Run(() =>
	{
		var button = Templated();
		var part = (Border)button.Template!.FindName("Part", button)!;
		Assert.True(VisualStateManager.GoToState(button, "Dim", useTransitions: false));
		var root = (FrameworkElement)button.Template!.FindName("Root", button)!;
		var board = VisualStateManager.GetVisualStateGroups(root)[0].States[1].Storyboard!;
		board.Seek(root, TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
		Assert.Equal(0.25, part.Opacity, 3);
	});

	[Fact]
	public void Groups_on_the_element_itself_remain_the_fallback() => Run(() =>
	{
		var button = new Button();
		var group = new VisualStateGroup { Name = "G" };
		group.States.Add(new VisualState { Name = "S" });
		VisualStateManager.SetVisualStateGroups(button, new List<VisualStateGroup> { group });
		Assert.True(VisualStateManager.GoToState(button, "S", true));
		Assert.Equal("S", group.CurrentState!.Name);
	});

	static Storyboard Board()
	{
		var board = new Storyboard();
		var anim = new DoubleAnimation { To = 0.9, Duration = TimeSpan.FromSeconds(10) };
		board.Children.Add(anim);
		board.SetTargetProperty(anim, UIElement.OpacityProperty);
		return board;
	}

	static (FrameworkElement root, VisualStateGroup group, Storyboard transitionBoard, Storyboard stateBoard)
		TransitionFixture()
	{
		var root = new Grid();
		var group = new VisualStateGroup { Name = "G" };
		var stateBoard = new Storyboard();
		var anim = new DoubleAnimation { To = 0.5, Duration = TimeSpan.FromSeconds(10) };
		stateBoard.Children.Add(anim);
		stateBoard.SetTargetProperty(anim, UIElement.OpacityProperty);
		group.States.Add(new VisualState { Name = "A" });
		group.States.Add(new VisualState { Name = "B", Storyboard = stateBoard });
		group.States.Add(new VisualState { Name = "C" });
		var transitionBoard = Board();
		group.Transitions.Add(new VisualTransition { Storyboard = Board() });
		group.Transitions.Add(new VisualTransition { From = "A", Storyboard = Board() });
		group.Transitions.Add(new VisualTransition { To = "B", Storyboard = Board() });
		group.Transitions.Add(new VisualTransition { From = "A", To = "B", Storyboard = transitionBoard });
		VisualStateManager.SetVisualStateGroups(root, new List<VisualStateGroup> { group });
		VisualStateManager.GoToElementState(root, "A", false);
		return (root, group, transitionBoard, stateBoard);
	}

	[Fact]
	public void With_transitions_the_From_and_To_transition_runs_before_the_state_storyboard() => Run(() =>
	{
		var (root, group, transitionBoard, stateBoard) = TransitionFixture();
		var changed = false;
		group.CurrentStateChanged += (_, _) => changed = true;
		Assert.True(VisualStateManager.GoToElementState(root, "B", true));
		Assert.Equal(1, transitionBoard.ActiveClocks.Count);
		Assert.Equal(0, stateBoard.ActiveClocks.Count);
		Assert.False(changed);
		transitionBoard.SkipToFill(root);
		// The completion of the transition starts the state storyboard.
		Assert.Equal(1, stateBoard.ActiveClocks.Count);
		Assert.True(changed);
	});

	[Fact]
	public void Without_transitions_no_transition_storyboard_runs_but_the_state_storyboard_begins() => Run(() =>
	{
		var (root, _, transitionBoard, stateBoard) = TransitionFixture();
		Assert.True(VisualStateManager.GoToElementState(root, "B", false));
		Assert.Equal(0, transitionBoard.ActiveClocks.Count);
		Assert.Equal(1, stateBoard.ActiveClocks.Count);
	});

	[Fact]
	public void The_default_transition_is_the_fallback_when_none_is_more_specific() => Run(() =>
	{
		var (root, group, transitionBoard, _) = TransitionFixture();
		var defaultBoard = group.Transitions[0].Storyboard!;
		VisualStateManager.GoToElementState(root, "B", false);
		Assert.True(VisualStateManager.GoToElementState(root, "C", true));
		Assert.Equal(1, defaultBoard.ActiveClocks.Count);
		Assert.Equal(0, transitionBoard.ActiveClocks.Count);
	});

	[Fact]
	public void To_only_beats_From_only_and_a_transition_naming_other_states_does_not_match() => Run(() =>
	{
		var root = new Grid();
		var group = new VisualStateGroup();
		foreach (var name in new[] { "A", "B", "C" }) group.States.Add(new VisualState { Name = name });
		var other = Board();
		var fromOnly = Board();
		var toOnly = Board();
		group.Transitions.Add(new VisualTransition { From = "B", To = "C", Storyboard = other });
		group.Transitions.Add(new VisualTransition { From = "A", Storyboard = fromOnly });
		group.Transitions.Add(new VisualTransition { To = "C", Storyboard = toOnly });
		VisualStateManager.SetVisualStateGroups(root, new List<VisualStateGroup> { group });
		VisualStateManager.GoToElementState(root, "A", true);
		VisualStateManager.GoToElementState(root, "C", true);
		Assert.Equal(0, other.ActiveClocks.Count);
		Assert.Equal(0, fromOnly.ActiveClocks.Count);
		Assert.Equal(1, toOnly.ActiveClocks.Count);
	});

	[Fact]
	public void A_new_state_animates_from_the_value_the_old_state_left() => Run(() =>
	{
		var root = new Grid { Opacity = 1 };
		var group = new VisualStateGroup();
		var a = new Storyboard();
		var animA = new DoubleAnimation { To = 0.5, Duration = TimeSpan.FromSeconds(1) };
		a.Children.Add(animA);
		a.SetTargetProperty(animA, UIElement.OpacityProperty);
		var b = new Storyboard();
		var animB = new DoubleAnimation { To = 1, Duration = TimeSpan.FromSeconds(1) };
		b.Children.Add(animB);
		b.SetTargetProperty(animB, UIElement.OpacityProperty);
		group.States.Add(new VisualState { Name = "A", Storyboard = a });
		group.States.Add(new VisualState { Name = "B", Storyboard = b });
		VisualStateManager.SetVisualStateGroups(root, new List<VisualStateGroup> { group });
		VisualStateManager.GoToElementState(root, "A", false);
		a.Seek(root, TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
		Assert.Equal(0.5, root.Opacity, 3);
		VisualStateManager.GoToElementState(root, "B", false);
		b.Seek(root, TimeSpan.FromSeconds(0.5), TimeSeekOrigin.BeginTime);
		Assert.Equal(0.75, root.Opacity, 3);
	});

	[Fact]
	public void A_transition_superseded_while_running_never_starts_its_state_storyboard() => Run(() =>
	{
		var (root, group, transitionBoard, stateBoard) = TransitionFixture();
		var changedTo = new List<string>();
		group.CurrentStateChanged += (_, e) => changedTo.Add(e.NewState.Name);
		VisualStateManager.GoToElementState(root, "B", true);
		Assert.Equal(1, transitionBoard.ActiveClocks.Count);
		VisualStateManager.GoToElementState(root, "C", false);
		Assert.Equal("C", group.CurrentState!.Name);
		Assert.Equal(0, transitionBoard.ActiveClocks.Count);
		Assert.Equal(0, stateBoard.ActiveClocks.Count);
		Assert.Equal(new[] { "C" }, changedTo);
	});

	[Fact]
	public void A_transition_with_no_duration_completes_synchronously() => Run(() =>
	{
		var root = new Grid();
		var group = new VisualStateGroup();
		group.States.Add(new VisualState { Name = "A" });
		group.States.Add(new VisualState { Name = "B" });
		group.Transitions.Add(new VisualTransition { To = "B", Storyboard = new Storyboard { Duration = TimeSpan.Zero } });
		VisualStateManager.SetVisualStateGroups(root, new List<VisualStateGroup> { group });
		var changed = false;
		group.CurrentStateChanged += (_, _) => changed = true;
		VisualStateManager.GoToElementState(root, "B", true);
		Assert.True(changed);
	});
}
