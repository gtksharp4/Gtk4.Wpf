using System;
using System.Collections.Generic;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfD = System.Windows.Documents;

namespace Microsoft.UI.Xaml.Documents;

[Markup.ContentProperty(Name = "Inlines")]
public class Span : Inline
{
	public Span()
	{
		Inlines = new InlineCollection(
			(i, inline) => { inline.Owner = Owner; Owner?.Invoke(); },
			(i, inline) => { inline.Owner = null; Owner?.Invoke(); });
	}

	public InlineCollection Inlines { get; }

	internal override void OnOwnerChanged()
	{
		foreach (var inline in Inlines)
			inline.Owner = Owner;
	}

	internal override void AppendText(global::System.Text.StringBuilder text)
	{
		foreach (var inline in Inlines)
			inline.AppendText(text);
	}

	internal override IEnumerable<TextElement> NestedTextElements => Inlines;

	internal virtual WpfD.Span CreatePeerSpan() => new WpfD.Span();

	internal sealed override WpfD.Inline CreatePeerInline()
	{
		var span = CreatePeerSpan();
		ApplyTextProperties(span);
		foreach (var inline in Inlines)
			span.Inlines.Add(inline.CreatePeerInline());
		return span;
	}
}

public sealed class Bold : Span
{
	public Bold()
	{
	}

	internal override WpfD.Span CreatePeerSpan() => new WpfD.Bold();
}

public sealed class Italic : Span
{
	public Italic()
	{
	}

	internal override WpfD.Span CreatePeerSpan() => new WpfD.Italic();
}

public sealed class Underline : Span
{
	public Underline()
	{
	}

	internal override WpfD.Span CreatePeerSpan() => new WpfD.Underline();
}

public sealed class LineBreak : Inline
{
	public LineBreak()
	{
	}

	internal override void AppendText(global::System.Text.StringBuilder text) => text.Append((char)10);

	internal override WpfD.Inline CreatePeerInline() => new WpfD.LineBreak();
}

public sealed class HyperlinkClickEventArgs : RoutedEventArgs
{
	internal HyperlinkClickEventArgs()
	{
	}
}

public sealed partial class Hyperlink : Span
{
	TypedEventHandler<Hyperlink, HyperlinkClickEventArgs>? _click;

	public Hyperlink()
	{
	}

	public static DependencyProperty NavigateUriProperty { get; } = DependencyProperty.Register(
		nameof(NavigateUri), typeof(Uri), typeof(Hyperlink), new PropertyMetadata(null!));

	public Uri NavigateUri
	{
		get => (Uri)GetValue(NavigateUriProperty);
		set => SetValue(NavigateUriProperty, value);
	}

	public event TypedEventHandler<Hyperlink, HyperlinkClickEventArgs> Click
	{
		add => _click += value;
		remove => _click -= value;
	}

	/// <summary>The access key of a link clicks it, as the access key of a button does.</summary>
	internal override void InvokeAccessKeyDefaultCore() =>
		_click?.Invoke(this, new HyperlinkClickEventArgs { OriginalSource = this });

	internal override WpfD.Span CreatePeerSpan()
	{
		var link = new WpfD.Hyperlink();
		HookFocusPeer(link);
		// The link only reports the click; NavigateUri is stored and the app decides what to open.
		link.Click += (s, e) => _click?.Invoke(this, new HyperlinkClickEventArgs { OriginalSource = this });
		return link;
	}
}

public partial class Block : TextElement
{
	internal Block()
	{
	}
}

[Markup.ContentProperty(Name = "Inlines")]
public sealed partial class Paragraph : Block
{
	public Paragraph()
	{
		Inlines = new InlineCollection(
			(i, inline) => { inline.Owner = SyncHost; Host?.Invoke(); },
			(i, inline) => { inline.Owner = null; Host?.Invoke(); });
	}

	public InlineCollection Inlines { get; }

	internal Action? Host { get; set; }

	void SyncHost() => Host?.Invoke();

	internal override IEnumerable<TextElement> NestedTextElements => Inlines;

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (!IsAccessKeyMember(dp))
			Host?.Invoke();
	}
}

public sealed class BlockCollection : IList<Block>
{
	readonly HookedList<Block> _list;

	internal BlockCollection(Action<int, Block> inserted, Action<int, Block> removed)
	{
		_list = new HookedList<Block>(inserted, removed);
	}

	public int Count => _list.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public Block this[int index]
	{
		get => _list[index];
		set => _list[index] = value;
	}

	public void Add(Block item) => _list.Add(item);

	public void Insert(int index, Block item) => _list.Insert(index, item);

	public void RemoveAt(int index) => _list.RemoveAt(index);

	public bool Remove(Block item) => _list.Remove(item);

	public void Clear() => _list.Clear();

	public int IndexOf(Block item) => _list.IndexOf(item);

	public bool Contains(Block item) => _list.Contains(item);

	public void CopyTo(Block[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

	public IEnumerator<Block> GetEnumerator() => _list.GetEnumerator();

	global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
