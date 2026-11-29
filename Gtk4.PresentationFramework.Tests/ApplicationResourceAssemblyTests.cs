using System;
using System.Reflection;
using System.Windows;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>
/// Application.ResourceAssembly, as WPF has it: the entry assembly by default, immutable once it has a value
/// (WPF-Space-Invaders-Game restarts itself with Process.Start(Application.ResourceAssembly.Location)).
/// </summary>
public class ApplicationResourceAssemblyTests
{
	[Fact]
	public void It_is_the_entry_assembly_by_default()
	{
		Assert.Same(Assembly.GetEntryAssembly(), Application.ResourceAssembly);
		Assert.False(string.IsNullOrEmpty(Application.ResourceAssembly.Location));
	}

	[Fact]
	public void Setting_the_value_it_already_has_is_allowed()
	{
		Application.ResourceAssembly = Application.ResourceAssembly;

		Assert.Same(Assembly.GetEntryAssembly(), Application.ResourceAssembly);
	}

	[Fact]
	public void It_cannot_be_changed_once_it_has_a_value()
	{
		_ = Application.ResourceAssembly;

		Assert.Throws<InvalidOperationException>(() => Application.ResourceAssembly = typeof(object).Assembly);
		Assert.Same(Assembly.GetEntryAssembly(), Application.ResourceAssembly);
	}
}
