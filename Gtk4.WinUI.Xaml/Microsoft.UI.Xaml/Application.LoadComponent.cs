using System;
using System.Reflection;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;

namespace Microsoft.UI.Xaml;

public partial class Application
{
	/// <summary>Loads the compiled XAML of <paramref name="component"/>.</summary>
	/// <exception cref="ArgumentNullException"><paramref name="component"/> or <paramref name="resourceLocator"/>
	/// is <see langword="null"/>.</exception>
	/// <exception cref="XamlParseException">The component's type has no markup-compiled XAML.</exception>
	public static void LoadComponent(object component, Uri resourceLocator)
		=> LoadComponent(component, resourceLocator, ComponentResourceLocation.Application);

	/// <summary>
	/// The markup compiler generates the XAML of an <c>x:Class</c> as the <c>InitializeComponent</c> method of its
	/// partial class (idempotent, so a constructor that already ran it is not repeated); this runs it. The
	/// <paramref name="resourceLocator"/> is not resolved: the compiled XAML is the one of the component's type, and
	/// <paramref name="componentResourceLocation"/> has no effect.
	/// </summary>
	public static void LoadComponent(object component, Uri resourceLocator,
		ComponentResourceLocation componentResourceLocation)
	{
		if (component == null) throw new ArgumentNullException(nameof(component));
		if (resourceLocator == null) throw new ArgumentNullException(nameof(resourceLocator));
		var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
		for (var type = component.GetType(); type != null; type = type.BaseType)
		{
			var init = type.GetMethod("InitializeComponent", flags, null, Type.EmptyTypes, null);
			if (init == null) continue;
			try
			{
				init.Invoke(component, null);
			}
			catch (TargetInvocationException e) when (e.InnerException != null)
			{
				global::System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
			}
			return;
		}
		throw new XamlParseException("Cannot locate resource '" + resourceLocator.OriginalString
			+ "': " + component.GetType().FullName + " has no compiled XAML.");
	}
}
