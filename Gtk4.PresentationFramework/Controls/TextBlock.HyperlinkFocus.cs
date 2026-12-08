using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Documents;

namespace System.Windows.Controls;

public partial class TextBlock
{
	/// <summary>Where one link starts in the label's text, counted in characters (code points), as GTK does.</summary>
	internal readonly struct LinkStart
	{
		public LinkStart(Hyperlink link, int start)
		{
			Link = link;
			Start = start;
		}

		public Hyperlink Link { get; }
		public int Start { get; }
	}

	string _labelMarkup = string.Empty;
	Hyperlink? _focusedLink;
	bool _steppingLinkFocus;
	int _rebuildDepth;
	int _pendingFocusIndex = -1;

	/// <summary>The link that has keyboard focus inside this block's label, or null.</summary>
	internal Hyperlink? FocusedLink => _focusedLink;

	/// <summary>
	/// GtkLabel keeps its own focus link (Tab walks the links, a focus rectangle is drawn round the one that has
	/// focus) but does not report which one, so the link is found from the label's cursor, which sits at the start of
	/// the focused link. Focus changes reach the links through <see cref="RefreshLinkFocus"/>.
	/// </summary>
	void AttachLinkFocus()
	{
		var label = _label;
		var focus = new Gtk.EventControllerFocus();
		focus.Enter += (s, e) => { RefreshLinkFocus(); QueueLinkFocusRefresh(); };
		focus.Leave += (s, e) => { RefreshLinkFocus(); QueueLinkFocusRefresh(); };
		label.AddController(focus);

		// Tab moves the focus link after the key reached the label, so the new link is read after the key.
		var key = new Gtk.EventControllerKey { PropagationPhase = Gtk.PropagationPhase.Capture };
		key.KeyPressed += (o, args) => QueueLinkFocusRefresh();
		label.AddController(key);
	}

	internal void QueueLinkFocusRefresh() => GLib.Idle.Add(() => { RefreshLinkFocus(); ApplyLinkTabStops(); return false; });

	/// <summary>The links in the order the label shows them, with the offset each one starts at.</summary>
	internal List<LinkStart> LinkStarts(bool resolve = true)
	{
		var result = new List<LinkStart>();
		string markup = _labelMarkup;
		int count = 0;
		for (int i = 0; i < markup.Length; i++)
		{
			char c = markup[i];
			if (c == '<')
			{
				int end = markup.IndexOf('>', i);
				if (end < 0) break;
				if (string.CompareOrdinal(markup, i, "<a ", 0, 3) == 0)
				{
					var href = HrefOfTag(markup.Substring(i, end - i));
					var link = resolve ? FindHyperlink(href) : null;
					if (link != null || !resolve) result.Add(new LinkStart(link!, count));
				}
				i = end;
			}
			else if (c == '&')
			{
				int end = markup.IndexOf(';', i);
				count++;
				if (end > 0) i = end;
			}
			else if (!char.IsLowSurrogate(c))
			{
				count++;
			}
		}
		return result;
	}

	static string? HrefOfTag(string tag)
	{
		int at = tag.IndexOf("href=\"", StringComparison.Ordinal);
		if (at < 0) return null;
		at += 6;
		int end = tag.IndexOf('"', at);
		return end < 0 ? null : Unescape(tag.Substring(at, end - at));
	}

	static string Unescape(string s)
	{
		if (s.IndexOf('&') < 0) return s;
		var sb = new StringBuilder(s.Length);
		for (int i = 0; i < s.Length; i++)
		{
			int end = s[i] == '&' ? s.IndexOf(';', i) : -1;
			if (end < 0)
			{
				sb.Append(s[i]);
				continue;
			}
			string name = s.Substring(i + 1, end - i - 1);
			switch (name)
			{
				case "amp": sb.Append('&'); break;
				case "lt": sb.Append('<'); break;
				case "gt": sb.Append('>'); break;
				case "quot": sb.Append('"'); break;
				case "apos": sb.Append('\''); break;
				default:
					sb.Append(name.StartsWith("#x", StringComparison.Ordinal)
						&& int.TryParse(name.Substring(2), Globalization.NumberStyles.HexNumber, null, out int hex)
						? char.ConvertFromUtf32(hex)
						: name.StartsWith("#", StringComparison.Ordinal) && int.TryParse(name.Substring(1), out int dec)
							? char.ConvertFromUtf32(dec) : s.Substring(i, end - i + 1));
					break;
			}
			i = end;
		}
		return sb.ToString();
	}

	int LabelCursor()
	{
		_label.GetSelectionBounds(out int start, out _);
		return start;
	}

	/// <summary>Sets <see cref="FocusedLink"/> from the label's focus and cursor, raising the link events.</summary>
	internal void RefreshLinkFocus()
	{
		if (_label == null || _steppingLinkFocus) return;
		Hyperlink? now = null;
		// IsFocus, not HasFocus: HasFocus needs an active toplevel, being the window's focus widget does not.
		if (_label.IsFocus)
		{
			int cursor = LabelCursor();
			var starts = LinkStarts();
			if (starts.Count > 0)
			{
				var match = starts.Where(s => s.Start == cursor).Select(s => s.Link).FirstOrDefault();
				now = match;
			}
		}
		if (ReferenceEquals(now, _focusedLink)) return;
		var old = _focusedLink;
		_focusedLink = now;
		old?.SetLinkFocused(false);
		// A peer rebuilt under a focused link starts focused (see the WinUI Hyperlink); clear any that is not current.
		foreach (var link in AutomationHyperlinks())
		{
			if (!ReferenceEquals(link, now) && link.IsLinkFocused) link.SetLinkFocused(false);
		}
		now?.SetLinkFocused(true);
	}

	/// <summary>
	/// Gives <paramref name="link"/> keyboard focus: the label takes the focus and GTK's own link navigation
	/// (the one Tab uses) is stepped to the link. False when the block is not shown or does not contain the link.
	/// </summary>
	internal bool FocusHyperlink(Hyperlink link, bool focusVisible)
	{
		if (_label == null) return false;
		var starts = LinkStarts();
		int target = starts.Where(s => ReferenceEquals(s.Link, link)).Select(s => s.Start).DefaultIfEmpty(-1).First();
		if (target < 0) return false;
		if (!GrabAndStep(target, starts.Count, focusVisible)) return false;
		RefreshLinkFocus();
		return ReferenceEquals(_focusedLink, link);
	}

	// The transient states (focus enters, the cursor sits on the first link) are not reported while stepping.
	// GTK starts at the first link not yet visited, so the target can be behind the cursor.
	bool GrabAndStep(int target, int linkCount, bool? focusVisible)
	{
		_steppingLinkFocus = true;
		try
		{
			_label.Focusable = true;
			if (!_label.GrabFocus()) return false;
			if (focusVisible.HasValue && _label.Root is Gtk.Window window) window.FocusVisible = focusVisible.Value;
			for (int step = 0; step <= linkCount && LabelCursor() != target; step++)
			{
				var direction = LabelCursor() > target ? Gtk.DirectionType.TabBackward : Gtk.DirectionType.TabForward;
				if (!_label.ChildFocus(direction)) break;
			}
			return true;
		}
		finally { _steppingLinkFocus = false; }
	}

	/// <summary>
	/// A caller that replaces all inlines (clear, then add each) brackets the change with these two, so the
	/// intermediate states do not end the focus of a link: it is restored once, at the end.
	/// </summary>
	internal void BeginInlineRebuild() => _rebuildDepth++;

	internal void EndInlineRebuild()
	{
		if (--_rebuildDepth > 0) return;
		int index = _pendingFocusIndex;
		_pendingFocusIndex = -1;
		if (_label != null) RestoreLinkFocus(index);
	}

	void NoteRebuiltFocus(int index)
	{
		if (index >= 0 && _pendingFocusIndex < 0) _pendingFocusIndex = index;
	}

	/// <summary>Index of the link the label's focus link is on (before a content change), or -1.</summary>
	int FocusedLinkIndex()
	{
		if (_label == null || _focusedLink == null || !_label.IsFocus) return -1;
		int cursor = LabelCursor();
		return LinkStarts(false).FindIndex(s => s.Start == cursor);
	}

	/// <summary>
	/// Setting new markup drops the label's focus link. A block that still has the focus puts it back on the
	/// link at the same index (the links are rebuilt by then), or lets the focus end when that link is gone.
	/// </summary>
	void RestoreLinkFocus(int index)
	{
		var starts = LinkStarts();
		if (index >= 0 && index < starts.Count && _label.IsFocus)
			GrabAndStep(starts[index].Start, starts.Count, null);
		RefreshLinkFocus();
	}

	/// <summary>
	/// A block none of whose links is a tab stop leaves the Tab order (the label is not focusable); Focus on a link
	/// still works because it makes the label focusable first. GTK offers no way to skip a single link.
	/// </summary>
	internal void ApplyLinkTabStops()
	{
		if (_label == null) return;
		var links = AutomationHyperlinks().ToList();
		if (links.Count == 0) return;
		_label.Focusable = _focusedLink != null || links.Any(l => l.LinkIsTabStop);
	}
}
