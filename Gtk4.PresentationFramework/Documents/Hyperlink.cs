using System;
using System.Collections.Generic;
using System.Windows.Navigation;

namespace System.Windows.Documents;

/// <summary>
/// An inline element that acts as a hyperlink. In a TextBlock it renders as a Pango
/// <c>&lt;a href="..."&gt;</c>: the real URI when <see cref="NavigateUri"/> is set, otherwise a synthetic
/// per-instance href so a Click-only link is drawn and activated as a link. Outside a TextBlock (FlowDocument
/// markup, drawn by a plain Pango layout that does not know <c>&lt;a&gt;</c>) a Click-only link is underlined.
/// </summary>
public partial class Hyperlink : Span
{
	/// <summary>The URI the hyperlink navigates to.</summary>
	public Uri? NavigateUri { get; set; }

	/// <summary>Identifies the bubbling Click routed event (shared with ButtonBase.ClickEvent, as in WPF).</summary>
	public static readonly RoutedEvent ClickEvent =
		System.Windows.Controls.Primitives.ButtonBase.ClickEvent.AddOwner(typeof(Hyperlink));

	/// <summary>Raised when the hyperlink is clicked; bubbles to ancestors.</summary>
	public event RoutedEventHandler Click
	{
		add => this.AddHandler(ClickEvent, value);
		remove => this.RemoveHandler(ClickEvent, value);
	}

	const string SyntheticScheme = "x-wpf-hyperlink:";
	static int _nextId;
	string? _syntheticHref;

	/// <summary>The href a Click-only link carries inside a TextBlock; never a navigable URI.</summary>
	internal string SyntheticHref =>
		_syntheticHref ??= SyntheticScheme + System.Threading.Interlocked.Increment(ref _nextId);

	/// <summary>The href this link is drawn with inside a TextBlock.</summary>
	internal string Href => NavigateUri?.ToString() ?? SyntheticHref;

	/// <summary>The href drawn: the real URI, or the synthetic one when an earlier link in the block shares the URI.</summary>
	string DrawnHref()
	{
		if (NavigateUri == null) return SyntheticHref;
		IEnumerable<Hyperlink>? siblings = OwningTextBlock?.AutomationHyperlinks() ?? OwningFlowDocument?.AllHyperlinks();
		if (siblings != null)
		{
			foreach (var other in siblings)
			{
				if (ReferenceEquals(other, this)) break;
				if (other.NavigateUri != null && other.Href == Href) return SyntheticHref;
			}
		}
		return Href;
	}

	internal static bool IsSyntheticHref(string? href) =>
		href != null && href.StartsWith(SyntheticScheme, StringComparison.Ordinal);

	/// <summary>The TextBlock whose text contains this link (through any Span), or null.</summary>
	internal Controls.TextBlock? OwningTextBlock
	{
		get
		{
			DependencyObject? current = Parent;
			for (int steps = 0; current != null && steps < 1000; steps++)
			{
				if (current is Controls.TextBlock tb) return tb;
				current = (current as FrameworkContentElement)?.Parent;
			}
			return null;
		}
	}

	/// <summary>The FlowDocument whose blocks contain this link, or null.</summary>
	internal FlowDocument? OwningFlowDocument
	{
		get
		{
			DependencyObject? current = Parent;
			for (int steps = 0; current != null && steps < 1000; steps++)
			{
				if (current is FlowDocument doc) return doc;
				current = (current as FrameworkContentElement)?.Parent;
			}
			return null;
		}
	}

	/// <inheritdoc/>
	internal override void AppendMarkup(System.Text.StringBuilder sb)
	{
		if (NavigateUri != null || OwningTextBlock != null || OwningFlowDocument != null)
		{
			sb.Append($"<a href=\"{PangoMarkup.Escape(DrawnHref())}\">");
			base.AppendMarkup(sb);
			sb.Append("</a>");
		}
		else
		{
			sb.Append("<u>");
			base.AppendMarkup(sb);
			sb.Append("</u>");
		}
	}

	/// <summary>Programmatically fires <see cref="Click"/> and <see cref="RequestNavigateEvent"/>.</summary>
	internal void OnClick()
	{
		if (!CanActivate) return;
		// WPF order (Hyperlink.OnClick): navigation, then Click, then the command.
		if (NavigateUri != null)
		{
			var args = new RequestNavigateEventArgs(NavigateUri, TargetName);
			RaiseEvent(args);
			if (!args.Handled) NavigateDefault(args);
		}
		RaiseEvent(new RoutedEventArgs(ClickEvent, this));
		CommandHelper.InvokeCommand();
	}
}
