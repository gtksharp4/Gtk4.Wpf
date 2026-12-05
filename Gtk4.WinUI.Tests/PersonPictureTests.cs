using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class PersonPictureTests : GtkTestBase
{
	[Theory]
	[InlineData("Piero Viano", "PV")]
	[InlineData("piero", "P")]
	[InlineData("  Ada   King Lovelace ", "AL")]
	[InlineData("Anna (Ann) Smith", "AS")]
	[InlineData("", "")]
	[InlineData("   ", "")]
	public void Initials_come_from_the_first_and_last_word_of_the_display_name(string name, string expected)
	{
		Assert.Equal(expected, PersonPicture.InitialsOf(name));
	}

	[Fact]
	public void Defaults_match_the_real_control()
	{
		Run(() =>
		{
			var p = new PersonPicture();
			Assert.Equal(string.Empty, p.DisplayName);
			Assert.Equal(string.Empty, p.Initials);
			Assert.Equal(0, p.BadgeNumber);
			Assert.Equal(string.Empty, p.BadgeText);
			Assert.False(p.IsGroup);
			Assert.False(p.PreferSmallImage);
			Assert.Null(p.ProfilePicture);
			Assert.Equal(string.Empty, p.TemplateSettings.ActualInitials);
		});
	}

	[Fact]
	public void TemplateSettings_ActualInitials_follow_Initials_and_DisplayName()
	{
		Run(() =>
		{
			var p = new PersonPicture { DisplayName = "Grace Hopper" };
			Assert.Equal("GH", p.TemplateSettings.ActualInitials);
			p.Initials = "XY";
			Assert.Equal("XY", p.TemplateSettings.ActualInitials);
			p.Initials = string.Empty;
			p.DisplayName = string.Empty;
			Assert.Equal(string.Empty, p.TemplateSettings.ActualInitials);
			p.DisplayName = "Alan Turing";
			p.IsGroup = true;
			Assert.Equal(string.Empty, p.TemplateSettings.ActualInitials);
		});
	}

	[Fact]
	public void It_is_42_square_by_default_and_follows_Width_and_Height()
	{
		Run(() =>
		{
			var p = new PersonPicture { DisplayName = "A B" };
			using var h = new LayoutHarness(p, 42, 42);
			Assert.Equal(42, p.Peer.ActualWidth, 1);
			var big = new PersonPicture { DisplayName = "A B" };
			using var h2 = new LayoutHarness(big, 96, 96);
			Assert.Equal(96, big.Peer.ActualWidth, 1);
		});
	}

	[Fact]
	public void The_badge_shows_a_number_capped_at_99_plus_or_the_text()
	{
		Run(() =>
		{
			var p = new PersonPicture { DisplayName = "A B", BadgeNumber = 7 };
			using var h = new LayoutHarness(p, 64, 64);
			var badge = ((TextBlock)Find(p, "badge"));
			Assert.Equal("7", badge.Text);
			p.BadgeNumber = 250;
			Assert.Equal("99+", badge.Text);
			p.BadgeText = "7 new messages";
			Assert.Equal("99+", badge.Text);
			p.BadgeNumber = 0;
			p.BadgeGlyph = "\uE700";
			Assert.Equal("\uE700", badge.Text);
			p.BadgeGlyph = string.Empty;
			Assert.Equal(Visibility.Collapsed, Find(p, "border").Visibility);
		});
	}

	static UIElement Find(PersonPicture p, string what)
	{
		// The picture's logical tree: root grid -> circle, initials, picture host, badge border -> badge text.
		var root = (Grid)System.Linq.Enumerable.First(p.LogicalChildren);
		var badgeBorder = (Border)root.Children[3];
		return what == "badge" ? badgeBorder.Child : badgeBorder;
	}
}
