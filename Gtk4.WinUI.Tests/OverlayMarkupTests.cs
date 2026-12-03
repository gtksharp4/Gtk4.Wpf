using System;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Flyouts, menus, tooltips and command bars written in XAML, generated, compiled and run.</summary>
public class OverlayMarkupTests : GtkTestBase
{
	const string Body = @"
<Grid x:Name=""RootGrid"">
  <CommandBar x:Name=""Bar"" VerticalAlignment=""Bottom"">
    <AppBarButton x:Name=""AddButton"" Label=""Add"" Click=""OnAdd""/>
    <CommandBar.SecondaryCommands>
      <AppBarButton x:Name=""SettingsButton"" Label=""Settings""/>
    </CommandBar.SecondaryCommands>
  </CommandBar>
  <Button x:Name=""Opener"" Content=""Open"" ToolTipService.ToolTip=""Opens the flyout"" HorizontalAlignment=""Left""
          VerticalAlignment=""Top"">
    <Button.Flyout>
      <Flyout x:Name=""Fly"" Placement=""Bottom"">
        <TextBlock x:Name=""FlyText"" Text=""Hello from the flyout""/>
      </Flyout>
    </Button.Flyout>
  </Button>
  <Border x:Name=""Pane"" Width=""80"" Height=""40"" HorizontalAlignment=""Right"" VerticalAlignment=""Top"">
    <Border.ContextFlyout>
      <MenuFlyout x:Name=""Menu"">
        <MenuFlyoutItem x:Name=""CopyItem"" Text=""Copy"" Click=""OnCopy""/>
        <MenuFlyoutSeparator/>
        <ToggleMenuFlyoutItem x:Name=""WrapItem"" Text=""Wrap""/>
      </MenuFlyout>
    </Border.ContextFlyout>
  </Border>
  <TextBlock x:Name=""Hint"" Text=""x"" VerticalAlignment=""Center"">
    <FlyoutBase.AttachedFlyout><Flyout x:Name=""Attached""><TextBlock Text=""attached""/></Flyout></FlyoutBase.AttachedFlyout>
  </TextBlock>
</Grid>";

	const string Code = @"
using Microsoft.UI.Xaml;
namespace GenApp
{
	public sealed partial class Sample
	{
		public Sample() { InitializeComponent(); }
		public int Adds;
		public int Copies;
		void OnAdd(object sender, RoutedEventArgs e) { Adds++; }
		void OnCopy(object sender, RoutedEventArgs e) { Copies++; }
	}
}";

	static T Get<T>(object page, string name) => (T)page.GetType().GetField(name,
		BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.GetValue(page)!;

	[Fact]
	public void A_generated_page_with_flyouts_menus_tooltips_and_a_command_bar_runs_in_a_window()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Body), Code);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var window = new Window { NoActivate = true, Content = page };
			try
			{
				window.Activate();
				var opener = Get<Button>(page, "Opener");
				Assert.True(OverlayHarness.Pump(() => opener.Peer.IsLoaded && opener.Peer.ActualWidth > 0 && window.Visible));

				var fly = Get<Flyout>(page, "Fly");
				Assert.Same(fly, opener.Flyout);
				Assert.Equal(FlyoutPlacementMode.Bottom, fly.Placement);
				((System.Windows.Controls.Button)opener.Peer).AutomationClick();
				Assert.True(fly.IsOpen);
				Assert.Same(Get<TextBlock>(page, "FlyText"), fly.Content);
				fly.Hide();

				Assert.Equal("Opens the flyout", ToolTipService.GetToolTip(opener));

				var menu = Get<MenuFlyout>(page, "Menu");
				Assert.Same(menu, Get<Border>(page, "Pane").ContextFlyout);
				Assert.Equal(3, menu.Items.Count);
				Assert.IsType<MenuFlyoutSeparator>(menu.Items[1]);
				var pane = Get<Border>(page, "Pane");
				pane.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, new System.Windows.Point(3, 3), 1, true);
				pane.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, new System.Windows.Point(3, 3), 1, false);
				Assert.True(menu.IsOpen);
				var copy = Get<MenuFlyoutItem>(page, "CopyItem");
				copy.ButtonPeer.AutomationClick();
				Assert.Equal(1, (int)type.GetField("Copies")!.GetValue(page)!);
				Assert.False(menu.IsOpen);

				var hint = Get<TextBlock>(page, "Hint");
				Assert.Same(Get<Flyout>(page, "Attached"), FlyoutBase.GetAttachedFlyout(hint));

				var bar = Get<CommandBar>(page, "Bar");
				var add = Get<AppBarButton>(page, "AddButton");
				Assert.Same(add, bar.PrimaryCommands[0]);
				((System.Windows.Controls.Button)add.Peer).AutomationClick();
				Assert.Equal(1, (int)type.GetField("Adds")!.GetValue(page)!);
				Assert.True(Get<AppBarButton>(page, "SettingsButton").IsInOverflow);
			}
			finally { window.Close(); }
		});
	}
}
