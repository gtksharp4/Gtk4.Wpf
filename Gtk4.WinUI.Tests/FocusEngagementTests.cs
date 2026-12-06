using System;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class FocusEngagementTests : GtkTestBase
{
	const uint Enter = 0xff0d, Escape = 0xff1b;

	static bool Press(Control c, uint key) => c.Peer.DispatchGtkKeyPressed(key, 0, Environment.TickCount);

	[Fact]
	public void Defaults_and_a_control_that_does_not_enable_engagement_stays_disengaged()
	{
		Run(() =>
		{
			var button = new Button();
			Assert.False(button.IsFocusEngagementEnabled);
			Assert.False(button.IsFocusEngaged);
			Assert.Equal(RequiresPointer.Never, button.RequiresPointer);
			int raised = 0;
			button.FocusEngaged += (s, e) => raised++;
			button.IsFocusEngaged = true;
			Assert.False(button.IsFocusEngaged);
			Assert.Equal(0, raised);
			button.RequiresPointer = RequiresPointer.WhenFocused;
			Assert.Equal(RequiresPointer.WhenFocused, button.RequiresPointer);
		});
	}

	[Fact]
	public void Enter_engages_and_Escape_disengages_with_the_events()
	{
		Run(() =>
		{
			var button = new Button { IsFocusEngagementEnabled = true };
			var log = new System.Collections.Generic.List<string>();
			button.FocusEngaged += (s, e) => log.Add("engaged:" + ReferenceEquals(s, button));
			button.FocusDisengaged += (s, e) => log.Add("disengaged");
			Assert.False(Press(button, Escape));
			Assert.True(Press(button, Enter));
			Assert.True(button.IsFocusEngaged);
			Assert.True(Press(button, Escape));
			Assert.False(button.IsFocusEngaged);
			Assert.Equal(new[] { "engaged:True", "disengaged" }, log);
		});
	}

	[Fact]
	public void RemoveFocusEngagement_and_turning_engagement_off_disengage()
	{
		Run(() =>
		{
			var button = new Button { IsFocusEngagementEnabled = true };
			int disengaged = 0;
			button.FocusDisengaged += (s, e) => disengaged++;
			button.IsFocusEngaged = true;
			button.RemoveFocusEngagement();
			Assert.False(button.IsFocusEngaged);
			button.IsFocusEngaged = true;
			button.IsFocusEngagementEnabled = false;
			Assert.False(button.IsFocusEngaged);
			Assert.Equal(2, disengaged);
			button.RemoveFocusEngagement();
			Assert.Equal(2, disengaged);
		});
	}
}
