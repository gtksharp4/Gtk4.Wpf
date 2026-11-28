using System.Collections;
using System.Collections.Generic;

namespace System.Windows.Documents;

public sealed partial class BlockCollection
{
	/// <summary>The first block, or null when the collection is empty.</summary>
	public Block? FirstBlock => _items.Count == 0 ? null : _items[0];

	/// <summary>The last block, or null when the collection is empty.</summary>
	public Block? LastBlock => _items.Count == 0 ? null : _items[_items.Count - 1];

	/// <summary>Inserts <paramref name="newItem"/> after <paramref name="previousSibling"/>.</summary>
	/// <exception cref="ArgumentNullException">An argument is null.</exception>
	/// <exception cref="ArgumentException"><paramref name="previousSibling"/> is not in the collection.</exception>
	public void InsertAfter(Block previousSibling, Block newItem) => Insert(previousSibling, newItem, 1);

	/// <summary>Inserts <paramref name="newItem"/> before <paramref name="nextSibling"/>.</summary>
	/// <exception cref="ArgumentNullException">An argument is null.</exception>
	/// <exception cref="ArgumentException"><paramref name="nextSibling"/> is not in the collection.</exception>
	public void InsertBefore(Block nextSibling, Block newItem) => Insert(nextSibling, newItem, 0);

	/// <summary>Adds all <paramref name="range"/> blocks to the end.</summary>
	public void AddRange(IEnumerable range)
	{
		if (range == null) throw new ArgumentNullException(nameof(range));
		var items = new List<Block>();
		foreach (var item in range)
			items.Add(item as Block ?? throw new ArgumentException(
				"The range holds an item that is not a Block.", nameof(range)));
		foreach (var block in items)
			Add(block);
	}

	void Insert(Block sibling, Block newItem, int offset)
	{
		if (sibling == null) throw new ArgumentNullException(nameof(sibling));
		if (newItem == null) throw new ArgumentNullException(nameof(newItem));
		int index = _items.IndexOf(sibling);
		if (index < 0)
			throw new ArgumentException("The block is not in the collection.", nameof(sibling));
		ContentParenting.Adopt(_owner, newItem, strict: false);
		_items.Insert(index + offset, newItem);
		RaiseChanged();
	}

	void RaiseChanged()
	{
		Changed?.Invoke();
		ContentParenting.Changed(_owner);
	}
}
