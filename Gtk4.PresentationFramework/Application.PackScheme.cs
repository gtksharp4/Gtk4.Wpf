namespace System.Windows;

public partial class Application
{
	// WPF registers the pack scheme (PackUriHelper) so new Uri("pack://application:,,,/x.png") parses.
	static Application() => PackScheme.EnsureRegistered();
}

/// <summary>Registers the process-global <c>pack</c> URI scheme with a generic-authority parser, once.</summary>
internal static class PackScheme
{
	static readonly object _lock = new object();

	internal static void EnsureRegistered()
	{
		if (UriParser.IsKnownScheme("pack")) return;
		lock (_lock)
		{
			if (UriParser.IsKnownScheme("pack")) return;
			try
			{
				UriParser.Register(new GenericUriParser(GenericUriParserOptions.GenericAuthority), "pack", -1);
			}
			catch (InvalidOperationException)
			{
				// Registered concurrently by another component.
			}
		}
	}
}
