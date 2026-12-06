using System;
using Microsoft.UI.Composition;
using Microsoft.UI.Content;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml;

/// <summary>
/// XAML content in a <see cref="ContentIsland"/> that the app connects to a site of its own
/// (<c>ChildSiteLink.Connect(xamlIsland.ContentIsland)</c>, or a desktop bridge). While the island is connected under
/// the island of a layer window and its site is visible, the content is shown in that window at the island's place
/// and size (see <c>DesktopWindowXamlSource</c>). <see cref="SystemBackdrop"/> is kept and read back only: the content has
/// no composition surface behind it to paint a backdrop on.
/// </summary>
public class XamlIsland : IDisposable
{
	readonly ContentIsland _island;
	readonly XamlContentHost _host;
	SystemBackdrop? _backdrop;
	bool _disposed;

	public XamlIsland()
	{
		_island = ContentIsland.Create(Hosting.CompositorSource.Shared.CreateContainerVisual());
		_host = new XamlContentHost(_island);
	}

	public UIElement Content
	{
		get => _host.Content!;
		set
		{
			if (_disposed)
				throw new ObjectDisposedException(nameof(XamlIsland));
			_host.Content = value;
		}
	}

	public ContentIsland ContentIsland => _island;

	public SystemBackdrop SystemBackdrop
	{
		get => _backdrop!;
		set => _backdrop = value;
	}

	public void Dispose()
	{
		if (_disposed)
			return;
		_disposed = true;
		_host.Dispose();
		_island.Dispose();
	}
}
