using System;
using System.Runtime.CompilerServices;
using Microsoft.UI.Content;
using Microsoft.UI.Xaml.Hosting;
using global::Windows.Foundation;

namespace Microsoft.UI.Input;

/// <summary>
/// The site's side of focus navigation for the XAML content its bridge or link hosts. <see cref="NavigateFocus"/> moves
/// focus into that content (first or last element, or the nearest one to the hint rectangle in a direction), and
/// <see cref="DepartFocusRequested"/> is raised when Tab, Shift+Tab or an arrow key leaves it; the key is handled until
/// the site moves focus. Content that is not XAML content shown by the layer (a bare composition island) holds no
/// focusable elements: <see cref="ContainsFocus"/> is false and <see cref="NavigateFocus"/> reports
/// <see cref="FocusNavigationResult.NoFocusableElements"/>.
/// </summary>
public sealed class InputFocusNavigationHost : InputObject
{
	static readonly ConditionalWeakTable<ChildSiteLink, InputFocusNavigationHost> _hosts =
		new ConditionalWeakTable<ChildSiteLink, InputFocusNavigationHost>();

	readonly ChildSiteLink _link;
	XamlContentHost? _attached;
	TypedEventHandler<InputFocusNavigationHost, FocusNavigationRequestEventArgs>? _depart;

	InputFocusNavigationHost(ChildSiteLink link)
	{
		_link = link;
	}

	/// <exception cref="ArgumentException">The site is not one of the layer's bridges.</exception>
	public static InputFocusNavigationHost GetForSiteBridge(IContentSiteBridge site)
	{
		if (site == null)
			throw new ArgumentNullException(nameof(site));
		var core = site switch
		{
			DesktopSiteBridge b => b.Core,
			DesktopAttachedSiteBridge a => a.Core,
			DesktopPopupSiteBridge p => p.Core,
			_ => null,
		};
		return core == null
			? throw new ArgumentException("The site is not a bridge of this layer.", nameof(site))
			: ForLink(core.Link);
	}

	/// <exception cref="ArgumentException">The link is not a <see cref="ChildSiteLink"/>.</exception>
	public static InputFocusNavigationHost GetForSiteLink(IContentSiteLink contentSiteLink)
	{
		if (contentSiteLink == null)
			throw new ArgumentNullException(nameof(contentSiteLink));
		return contentSiteLink is ChildSiteLink link
			? ForLink(link)
			: throw new ArgumentException("The link is not a ChildSiteLink of this layer.", nameof(contentSiteLink));
	}

	static InputFocusNavigationHost ForLink(ChildSiteLink link) => _hosts.GetValue(link, l => new InputFocusNavigationHost(l));

	public bool ContainsFocus => Content?.HasFocus == true;

	public event TypedEventHandler<InputFocusNavigationHost, FocusNavigationRequestEventArgs> DepartFocusRequested
	{
		add
		{
			_depart += value;
			Attach();
		}
		remove => _depart -= value;
	}

	XamlContentHost? Content => _link.ConnectedIsland is { } island ? XamlContentHost.For(island) : null;

	public FocusNavigationResult NavigateFocus(FocusNavigationRequest request)
	{
		if (request == null)
			throw new ArgumentNullException(nameof(request));
		var content = Content;
		if (content == null)
			return FocusNavigationResult.NoFocusableElements;
		var kind = request.Reason switch
		{
			FocusNavigationReason.Last => FocusKind.Last,
			FocusNavigationReason.Left => FocusKind.Left,
			FocusNavigationReason.Up => FocusKind.Up,
			FocusNavigationReason.Right => FocusKind.Right,
			FocusNavigationReason.Down => FocusKind.Down,
			_ => FocusKind.First,
		};
		return content.MoveFocusInto(kind, request.HintRect ?? default);
	}

	/// <summary>Listens to the content that is hosted now; called when a handler is added.</summary>
	void Attach()
	{
		var content = Content;
		if (content == null || ReferenceEquals(content, _attached))
			return;
		if (_attached != null)
			_attached.Departing -= OnDeparting;
		_attached = content;
		content.Departing += OnDeparting;
	}

	bool OnDeparting(FocusKind kind, Rect hint)
	{
		if (_depart == null)
			return false;
		var reason = kind switch
		{
			FocusKind.Last => FocusNavigationReason.Last,
			FocusKind.Left => FocusNavigationReason.Left,
			FocusKind.Up => FocusNavigationReason.Up,
			FocusKind.Right => FocusNavigationReason.Right,
			FocusKind.Down => FocusNavigationReason.Down,
			_ => FocusNavigationReason.First,
		};
		_depart(this, new FocusNavigationRequestEventArgs(FocusNavigationRequest.Create(reason, hint)));
		return true;
	}
}
