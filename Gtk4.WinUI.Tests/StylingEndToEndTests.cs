using System;
using System.Linq;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// A templated Button-like control written in XAML (implicit style, ControlTemplate, TemplateBinding, visual states)
/// compiled by the markup compiler against the real runtime and driven with the engine's pointer seams.
/// </summary>
public class StylingEndToEndTests : GtkTestBase
{
	const string Code = @"
using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
namespace GenApp
{
	public class Chip : ContentControl
	{
		public Chip() { DefaultStyleKey = typeof(Chip); }
		public Border Chrome;
		public int Applied;
		protected override void OnApplyTemplate()
		{
			Applied++;
			Chrome = (Border)GetTemplateChild(""Chrome"");
		}
	}
	public partial class Sample : Page
	{
		public Sample() { InitializeComponent(); }
	}
}";

	const string Body = @"
<Page.Resources>
	<Style TargetType=""local:Chip"">
		<Setter Property=""Background"" Value=""#FF0A0A0A""/>
		<Setter Property=""Foreground"" Value=""White""/>
		<Setter Property=""Template"">
			<Setter.Value>
				<ControlTemplate TargetType=""local:Chip"">
					<Border x:Name=""Chrome"" Background=""{TemplateBinding Background}"" Padding=""8"" CornerRadius=""4"">
						<VisualStateManager.VisualStateGroups>
							<VisualStateGroup x:Name=""CommonStates"">
								<VisualState x:Name=""Normal""/>
								<VisualState x:Name=""PointerOver"">
									<VisualState.Setters>
										<Setter Target=""Chrome.Background"" Value=""#FF00AA00""/>
									</VisualState.Setters>
								</VisualState>
								<VisualState x:Name=""Pressed"">
									<Storyboard>
										<ObjectAnimationUsingKeyFrames Storyboard.TargetName=""Chrome"" Storyboard.TargetProperty=""Background"">
											<DiscreteObjectKeyFrame KeyTime=""0"" Value=""#FFAA0000""/>
										</ObjectAnimationUsingKeyFrames>
										<DoubleAnimation Storyboard.TargetName=""Label"" Storyboard.TargetProperty=""Opacity""
											To=""0.5"" Duration=""0:0:0.1""/>
									</Storyboard>
								</VisualState>
								<VisualState x:Name=""Disabled"">
									<VisualState.Setters>
										<Setter Target=""Label.Opacity"" Value=""0.3""/>
									</VisualState.Setters>
								</VisualState>
							</VisualStateGroup>
						</VisualStateManager.VisualStateGroups>
						<ContentPresenter x:Name=""Label"" Content=""{TemplateBinding Content}""
							Foreground=""{TemplateBinding Foreground}""/>
					</Border>
				</ControlTemplate>
			</Setter.Value>
		</Setter>
	</Style>
</Page.Resources>
<StackPanel>
	<local:Chip x:Name=""First"" Content=""Go""/>
	<local:Chip x:Name=""Second"" Content=""Stop"" Background=""#FF111111""/>
</StackPanel>";

	static Page Create()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Body), Code);
		return (Page)Activator.CreateInstance(type)!;
	}

	static ContentControl Chip(Page page, string name) => (ContentControl)page.FindName(name);

	static Border ChromeOf(ContentControl chip) => (Border)chip.GetType().GetField("Chrome")!.GetValue(chip)!;

	static string State(ContentControl chip) =>
		VisualStateManager.GetVisualStateGroups(((Control)chip).TemplateRoot!)[0].CurrentState?.Name ?? "";

	static Color ColorOf(Border border) => ((SolidColorBrush)border.Background).Color;

	[Fact]
	public void An_implicit_style_gives_each_chip_its_own_template_instance_with_template_bindings()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Body), Code);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var first = Chip(page, "First");
			var second = Chip(page, "Second");
			Assert.NotSame(ChromeOf(first), ChromeOf(second));
			Assert.Equal(1, (int)first.GetType().GetField("Applied")!.GetValue(first)!);
			Assert.Equal(Color.FromArgb(255, 10, 10, 10), ColorOf(ChromeOf(first)));
			Assert.Equal(Color.FromArgb(255, 17, 17, 17), ColorOf(ChromeOf(second)));
			var label = (ContentPresenter)ChromeOf(first).Child;
			Assert.Equal("Go", label.Content);
			Assert.Equal(Color.FromArgb(255, 255, 255, 255), ((SolidColorBrush)label.Foreground).Color);
			first.Content = "Went";
			Assert.Equal("Went", label.Content);
			Assert.Equal("Stop", ((ContentPresenter)ChromeOf(second).Child).Content);
		});
	}

	[Fact]
	public void Pointer_over_pressed_and_disabled_change_the_template_parts()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Body), Code);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var chip = Chip(page, "First");
			var chrome = ChromeOf(chip);
			var label = (ContentPresenter)chrome.Child;
			Assert.Equal("Normal", State(chip));

			chip.Peer.SimulateMouseEnterForTest();
			Assert.Equal("PointerOver", State(chip));
			Assert.Equal(Color.FromArgb(255, 0, 170, 0), ColorOf(chrome));

			chip.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new System.Windows.Point(2, 2), 1, true);
			Assert.Equal("Pressed", State(chip));
			Assert.Equal(Color.FromArgb(255, 170, 0, 0), ColorOf(chrome));
			AnimationClock.Manual = true;
			try
			{
				AnimationClock.Advance(TimeSpan.FromMilliseconds(50));
			}
			finally
			{
				AnimationClock.Manual = false;
			}

			chip.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new System.Windows.Point(2, 2), 1, false);
			chip.Peer.SimulateMouseLeaveForTest();
			Assert.Equal("Normal", State(chip));
			Assert.Equal(Color.FromArgb(255, 10, 10, 10), ColorOf(chrome));
			Assert.Equal(1.0, label.Opacity);

			chip.IsEnabled = false;
			Assert.Equal("Disabled", State(chip));
			Assert.Equal(0.3, label.Opacity);
			chip.IsEnabled = true;
			Assert.Equal(1.0, label.Opacity);
		});
	}

	[Fact]
	public void The_chip_peer_shows_the_template_not_its_own_default_look()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Body), Code);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var chip = (Control)Chip(page, "First");
			var peer = (System.Windows.Controls.Control)chip.Peer;
			Assert.NotNull(peer.Template);
			Assert.Same(chip.TemplateRoot!.Peer, peer.Template!.CreateVisualTree());
		});
	}
}
