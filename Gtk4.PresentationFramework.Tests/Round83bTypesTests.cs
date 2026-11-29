using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>Round 83 (lane b): the new WPF types and the Fluent ScrollViewer wiring.</summary>
public class Round83bTypesTests : WpfGtkTestBase
{
	const string Fluent = "pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.xaml";

	sealed class SquareEase : IEasingFunction
	{
		public double Ease(double normalizedTime) => normalizedTime * normalizedTime;
	}

	static Style FluentStyle(Type type)
	{
		var d = new ResourceDictionary { Source = UnitConverters.ParseUri(Fluent) };
		return (Style)d[type]!;
	}

	// ── PointAnimationUsingKeyFrames ─────────────────────────────────────

	static Point Sample(PointAnimationUsingKeyFrames anim, double seconds)
	{
		var target = new Border();
		var board = new Storyboard();
		board.Children.Add(anim);
		board.SetTargetProperty(anim, UIElement.RenderTransformOriginProperty);
		board.Begin(target, true);
		board.Seek(target, TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
		return target.RenderTransformOrigin;
	}

	static PointAnimationUsingKeyFrames Frames(params PointKeyFrame[] frames)
	{
		var anim = new PointAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(2) };
		foreach (var f in frames) anim.KeyFrames.Add(f);
		return anim;
	}

	static KeyTime T(double s) => KeyTime.FromTimeSpan(TimeSpan.FromSeconds(s));

	[Fact]
	public void Linear_frames_interpolate_between_key_times() => Run(() =>
	{
		var anim = Frames(new LinearPointKeyFrame(new Point(1, 1), T(1)), new LinearPointKeyFrame(new Point(0, 0.5), T(2)));
		var mid = Sample(anim, 0.5);
		Assert.Equal(0.5, mid.X, 2);
		var held = Sample(Frames(new LinearPointKeyFrame(new Point(1, 1), T(1)), new LinearPointKeyFrame(new Point(0, 0.5), T(2))), 1);
		Assert.Equal(1, held.X, 2);
		var end = Sample(Frames(new LinearPointKeyFrame(new Point(1, 1), T(1)), new LinearPointKeyFrame(new Point(0, 0.5), T(2))), 1.5);
		Assert.Equal(0.5, end.X, 2);
		Assert.Equal(0.75, end.Y, 2);
	});

	[Fact]
	public void Discrete_frame_jumps_at_its_key_time() => Run(() =>
	{
		Func<PointAnimationUsingKeyFrames> make = () => Frames(new DiscretePointKeyFrame(new Point(1, 1), T(1)));
		Assert.Equal(0, Sample(make(), 0.5).X, 2);
		Assert.Equal(1, Sample(make(), 1).X, 2);
	});

	[Fact]
	public void Easing_and_spline_frames_apply_their_curves() => Run(() =>
	{
		var easing = new EasingPointKeyFrame(new Point(1, 0), T(1)) { EasingFunction = new SquareEase() };
		Assert.Equal(0.25, Sample(Frames(easing), 0.5).X, 2);
		var spline = new SplinePointKeyFrame(new Point(1, 0), T(1), new KeySpline(0, 0, 1, 1));
		Assert.Equal(0.5, Sample(Frames(spline), 0.5).X, 2);
	});

	[Fact]
	public void PointAnimationUsingKeyFrames_builds_from_xaml() => Run(() =>
	{
		var board = (Storyboard)XamlReader.Parse(
			"<Storyboard xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>"
			+ "<PointAnimationUsingKeyFrames Storyboard.TargetProperty='RenderTransformOrigin'>"
			+ "<EasingPointKeyFrame KeyTime='0:0:1' Value='1,1'/><LinearPointKeyFrame KeyTime='0:0:2' Value='0,0'/>"
			+ "</PointAnimationUsingKeyFrames></Storyboard>");
		var anim = (PointAnimationUsingKeyFrames)board.Children[0];
		Assert.Equal(2, anim.KeyFrames.Count);
		Assert.Equal(new Point(1, 1), anim.KeyFrames[0].Value);
	});

	[Fact]
	public void The_Fluent_ProgressBar_template_and_its_indeterminate_storyboard_build() => Run(() =>
	{
		var style = FluentStyle(typeof(ProgressBar));
		Assert.NotNull(style.Setters);
		var root = (FrameworkElement)new ProgressBar { Style = style, IsIndeterminate = true }
			.Template!.CreateVisualTree()!;
		var groups = VisualStateManager.GetVisualStateGroups(root);
		Assert.Contains(groups, g => System.Linq.Enumerable.Any(g.States, s => s.Name == "Indeterminate" && s.Storyboard != null));
	});

	// ── Fluent styles ────────────────────────────────────────────────────

	[Fact]
	public void The_five_Fluent_styles_build_their_templates() => Run(() =>
	{
		foreach (var type in new[] { typeof(ScrollViewer), typeof(ProgressBar), typeof(RadioButton),
			typeof(TabControl), typeof(DatePicker) })
		{
			var style = FluentStyle(type);
			var control = (Control)Activator.CreateInstance(type)!;
			control.Style = style;
			Assert.True(control.Template != null, type.Name);
			Assert.NotNull(control.Template!.CreateVisualTree());
		}
	});

	[Fact]
	public void The_Fluent_ScrollViewer_template_has_a_ScrollContentPresenter_part() => Run(() =>
	{
		var sv = new ScrollViewer { Style = FluentStyle(typeof(ScrollViewer)), Content = new TextBlock() };
		var part = sv.Template!.FindName("PART_ScrollContentPresenter", sv);
		var presenter = Assert.IsType<ScrollContentPresenter>(part);
		Assert.Same(sv, presenter.ScrollOwner);
	});

	[Fact]
	public void The_Fluent_ProgressBar_and_RadioButton_setters_apply() => Run(() =>
	{
		var bar = new ProgressBar { Style = FluentStyle(typeof(ProgressBar)) };
		Assert.Equal(4, bar.Height);
		var radio = new RadioButton { Style = FluentStyle(typeof(RadioButton)) };
		Assert.Equal(120, radio.MinWidth);
	});

	// ── ScrollViewer read-only DPs and ScrollContentPresenter ────────────

	static ScrollViewer Realized(bool fluent, out Gtk.Adjustment vadj)
	{
		var sv = new ScrollViewer { Content = new TextBlock { Text = "x" } };
		if (fluent) sv.Style = FluentStyle(typeof(ScrollViewer));
		var sw = (Gtk.ScrolledWindow)sv.Widget;
		vadj = sw.Vadjustment!;
		vadj.Configure(0, 0, 500, 20, 100, 100);
		return sv;
	}

	[Fact]
	public void The_scroll_values_are_public_read_only_dependency_properties() => Run(() =>
	{
		foreach (var dp in new[]
		{
			ScrollViewer.HorizontalOffsetProperty, ScrollViewer.VerticalOffsetProperty,
			ScrollViewer.ExtentWidthProperty, ScrollViewer.ExtentHeightProperty,
			ScrollViewer.ViewportWidthProperty, ScrollViewer.ViewportHeightProperty,
			ScrollViewer.ScrollableWidthProperty, ScrollViewer.ScrollableHeightProperty,
			ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty,
			ScrollViewer.ComputedVerticalScrollBarVisibilityProperty,
		})
			Assert.True(dp.ReadOnly);
	});

	[Fact]
	public void A_binding_to_VerticalOffset_follows_ScrollToVerticalOffset() => Run(() =>
	{
		var sv = Realized(false, out _);
		var text = new TextBlock();
		text.SetBinding(TextBlock.TagProperty, new Binding("VerticalOffset") { Source = sv });
		sv.ScrollToVerticalOffset(50);
		Assert.Equal(50.0, (double)text.Tag!, 3);
		Assert.Equal(50.0, (double)sv.GetValue(ScrollViewer.VerticalOffsetProperty)!, 3);
		Assert.Equal(400.0, (double)sv.GetValue(ScrollViewer.ScrollableHeightProperty)!, 3);
		Assert.Equal(Visibility.Visible, sv.ComputedVerticalScrollBarVisibility);
	});

	[Fact]
	public void ScrollableHeight_follows_the_content_growing() => Run(() =>
	{
		var sv = Realized(false, out var vadj);
		vadj.Configure(0, 0, 900, 20, 100, 100);
		Assert.Equal(800.0, (double)sv.GetValue(ScrollViewer.ScrollableHeightProperty)!, 3);
	});

	[Fact]
	public void A_Fluent_ScrollViewer_scrolls_through_its_presenter_and_stays_native() => Run(() =>
	{
		var sv = Realized(true, out _);
		var presenter = (ScrollContentPresenter)sv.Template!.FindName("PART_ScrollContentPresenter", sv)!;
		Assert.Equal(500, presenter.ExtentHeight);
		Assert.Equal(100, presenter.ViewportHeight);
		int changed = 0;
		sv.ScrollChanged += (_, _) => changed++;
		presenter.SetVerticalOffset(50);
		Assert.Equal(50, sv.VerticalOffset);
		Assert.Equal(50, presenter.VerticalOffset);
		Assert.True(changed > 0);
		sv.CanContentScroll = true;
		Assert.True(presenter.CanContentScroll);
		sv.CanContentScroll = false;
		Assert.False(presenter.CanContentScroll);
	});

	[Fact]
	public void A_Fluent_ScrollViewer_keeps_its_content_hosted_in_the_native_widget() => Run(() =>
	{
		var content = new TextBlock { Text = "hi" };
		var sv = new ScrollViewer { Content = content, DataContext = "ctx" };
		sv.Style = FluentStyle(typeof(ScrollViewer));
		var sw = (Gtk.ScrolledWindow)sv.Widget;
		Assert.NotNull(sw.Child);
		Assert.Same(sv, content.LogicalParent);
		Assert.Equal("ctx", content.DataContext);
		var peer = new System.Windows.Automation.Peers.ScrollViewerAutomationPeer(sv);
		var children = peer.GetChildren();
		Assert.Single(children!);
	});

	[Fact]
	public void A_Fluent_RadioButton_with_element_content_reports_it_once() => Run(() =>
	{
		var radio = new RadioButton { Style = FluentStyle(typeof(RadioButton)), Content = new Button() };
		var peer = System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(radio);
		var child = Assert.Single(peer!.GetChildren()!);
		Assert.Same(System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement((UIElement)radio.Content!), child);
	});

	// ── Small types ──────────────────────────────────────────────────────

	[Fact]
	public void TabPanel_is_a_Panel_that_wraps_its_children_in_rows() => Run(() =>
	{
		var panel = new TabPanel();
		Assert.IsAssignableFrom<Panel>(panel);
		for (int i = 0; i < 3; i++) panel.Children.Add(new Border { Width = 100, Height = 20 });
		panel.Measure(new Size(250, 500));
		Assert.Equal(40, panel.DesiredSize.Height);
		panel.Arrange(new Rect(0, 0, 250, 40));
		Assert.Equal(new Rect(0, 0, 125, 20), ((UIElement)panel.Children[0]).ArrangeRect);
		Assert.Equal(new Rect(125, 0, 125, 20), ((UIElement)panel.Children[1]).ArrangeRect);
		Assert.Equal(new Rect(0, 20, 250, 20), ((UIElement)panel.Children[2]).ArrangeRect);
		panel.Measure(new Size(1000, 500));
		Assert.Equal(20, panel.DesiredSize.Height);
	});

	[Fact]
	public void DatePickerTextBox_is_a_TextBox_in_Primitives() => Run(() =>
	{
		var box = new DatePickerTextBox();
		Assert.IsAssignableFrom<TextBox>(box);
		Assert.Equal("System.Windows.Controls.Primitives", typeof(DatePickerTextBox).Namespace);
	});

	[Fact]
	public void UseLayoutRounding_defaults_to_false_and_inherits() => Run(() =>
	{
		var parent = new Grid();
		var child = new Border();
		parent.Children.Add(child);
		Assert.False(parent.UseLayoutRounding);
		parent.UseLayoutRounding = true;
		Assert.True(child.UseLayoutRounding);
	});

	[Fact]
	public void RelativeSource_has_the_WPF_defaults_and_parses_in_runtime_xaml() => Run(() =>
	{
		var rs = new RelativeSource();
		Assert.Equal(RelativeSourceMode.FindAncestor, rs.Mode);
		Assert.Equal(1, rs.AncestorLevel);
		var stack = (StackPanel)XamlReader.Parse(
			"<StackPanel xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>"
			+ "<TextBlock Text='{Binding Orientation, RelativeSource={RelativeSource Mode=FindAncestor, AncestorType={x:Type StackPanel}}}'/>"
			+ "<TextBlock Text='{Binding Orientation, RelativeSource={RelativeSource AncestorType=StackPanel}}'/>"
			+ "</StackPanel>");
		Assert.Equal(2, stack.Children.Count);
		var window = new Window { Content = stack };
		window.Show();
		try
		{
			window.UpdateLayout();
			foreach (TextBlock tb in stack.Children) Assert.Equal("Vertical", tb.Text);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Panel_ZIndex_defaults_to_zero_and_round_trips() => Run(() =>
	{
		var child = new Border();
		Assert.Equal(0, Panel.GetZIndex(child));
		Panel.SetZIndex(child, 7);
		Assert.Equal(7, Panel.GetZIndex(child));
	});
}
