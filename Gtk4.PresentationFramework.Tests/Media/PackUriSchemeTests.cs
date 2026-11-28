using System;
using System.Runtime.CompilerServices;
using System.Windows;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Media;

/// <summary>WPF registers the pack scheme (PackUriHelper) so pack://application:,,,/x parses.</summary>
public class PackUriSchemeTests
{
	static void InitApplicationType() => RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);

	[Fact]
	public void A_pack_application_uri_parses_after_the_Application_type_is_initialized()
	{
		InitApplicationType();
		var uri = new Uri("pack://application:,,,/Assets/x.png");
		Assert.Equal("/Assets/x.png", uri.AbsolutePath);
		Assert.Equal("pack", uri.Scheme);
	}

	[Fact]
	public void The_component_and_siteoforigin_forms_parse()
	{
		InitApplicationType();
		Assert.Equal("/Asm;component/x.png", new Uri("pack://application:,,,/Asm;component/x.png").AbsolutePath);
		Assert.Equal("/x.png", new Uri("pack://siteoforigin:,,,/x.png").AbsolutePath);
	}

	[Fact]
	public void Registering_twice_does_not_throw()
	{
		var scheme = typeof(Application).Assembly.GetType("System.Windows.PackScheme")!;
		var register = scheme.GetMethod("EnsureRegistered", System.Reflection.BindingFlags.NonPublic
			| System.Reflection.BindingFlags.Static)!;
		register.Invoke(null, null);
		register.Invoke(null, null);
		Assert.True(UriParser.IsKnownScheme("pack"));
	}
}
