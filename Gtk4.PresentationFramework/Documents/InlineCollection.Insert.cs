using System.Collections;
using System.Collections.Generic;

namespace System.Windows.Documents;

public sealed partial class InlineCollection
{
	/// <summary>The first inline, or null when the collection is empty.</summary>
	public Inline? FirstInline => _items.Count == 0 ? null : _items[0];

	/// <summary>The last inline, or null when the collection is empty.</summary>
	public Inline? LastInline => _items.Count == 0 ? null : _items[_items.Count - 1];

	/// <summary>Inserts <paramref name="newItem"/> after <paramref name="previousSibling"/>.</summary>
	/// <exception cref="ArgumentNullException">An argument is null.</exception>
	/// <exception cref="ArgumentException"><paramref name="previousSibling"/> is not in the collection.</exception>
	public void InsertAfter(Inline previousSibling, Inline newItem) => Insert(previousSibling, newItem, 1);

	/// <summary>Inserts <paramref name="newItem"/> before <paramref name="nextSibling"/>.</summary>
	/// <exception cref="ArgumentNullException">An argument is null.</exception>
	/// <exception cref="ArgumentException"><paramref name="nextSibling"/> is not in the collection.</exception>
	public void InsertBefore(Inline nextSibling, Inline newItem) => Insert(nextSibling, newItem, 0);

	/// <summary>Adds all <paramref name="range"/> inlines to the end.</summary>
	public void AddRange(IEnumerable range)
	{
		if (range == null) throw new ArgumentNullException(nameof(range));
		var items = new List<Inline>();
		foreach (var item in range)
			items.Add(item as Inline ?? throw new ArgumentException(
				"The range holds an item that is not a Inline.", nameof(range)));
		foreach (var inline in items)
			Add(inline);
	}

	void Insert(Inline sibling, Inline newItem, int offset)
	{
		if (sibling == null) throw new ArgumentNullException(nameof(sibling));
		if (newItem == null) throw new ArgumentNullException(nameof(newItem));
		int index = _items.IndexOf(sibling);
		if (index < 0)
			throw new ArgumentException("The inline is not in the collection.", nameof(sibling));
		ContentParenting.Adopt(_owner, newItem, strict: false);
		_items.Insert(index + offset, newItem);
		Changed?.Invoke();
		ContentParenting.Changed(_owner);
	}
}
