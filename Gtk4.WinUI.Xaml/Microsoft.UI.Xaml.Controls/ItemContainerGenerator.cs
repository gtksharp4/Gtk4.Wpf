using System;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Maps the items of an <see cref="ItemsControl"/> to the containers realized for them, and lets a panel realize and
/// release containers: <c>StartAt</c> and <c>GenerateNext</c> create (or return) the containers one after another,
/// <c>PrepareItemContainer</c> shows an item in a container the caller added to its panel, <c>Remove</c>,
/// <c>RemoveAll</c> and <c>Recycle</c> release them. Only a control whose panel virtualizes
/// (<see cref="VirtualizingPanel"/>) generates on demand; for any other control every container is realized at once,
/// so <c>GenerateNext</c> returns the existing ones and the release methods do nothing. A <see cref="GeneratorPosition"/>
/// counts the realized items (see <see cref="GeneratorPosition"/>).
/// </summary>
public sealed class ItemContainerGenerator
{
	readonly ItemsControl _owner;
	int _next = -1;
	GeneratorDirection _direction;
	bool _running;

	internal ItemContainerGenerator(ItemsControl owner)
	{
		_owner = owner;
	}

	public event ItemsChangedEventHandler? ItemsChanged;

	internal void RaiseItemsChanged(ItemsChangedEventArgs args) => ItemsChanged?.Invoke(this, args);

	public object ItemFromContainer(DependencyObject container) => _owner.ItemFromContainer(container);

	public DependencyObject ContainerFromItem(object item) => _owner.ContainerFromItem(item);

	public int IndexFromContainer(DependencyObject container) => _owner.IndexFromContainer(container);

	public DependencyObject ContainerFromIndex(int index) => _owner.ContainerFromIndex(index);

	/// <summary>This generator when <paramref name="panel"/> is the control's items panel, otherwise null.</summary>
	public ItemContainerGenerator GetItemContainerGeneratorForPanel(Panel panel) =>
		ReferenceEquals(panel, _owner.ItemsPanelRoot) ? this : null!;

	/// <summary>
	/// Starts generating at <paramref name="position"/> in <paramref name="direction"/>. When
	/// <paramref name="allowStartAtRealizedItem"/> is false and the position is on a realized item, generation starts at
	/// the item after it (before it going backward).
	/// </summary>
	public void StartAt(GeneratorPosition position, GeneratorDirection direction, bool allowStartAtRealizedItem)
	{
		if (_running)
			throw new InvalidOperationException("The generator is already running; call Stop first.");
		int start = IndexFromGeneratorPosition(position);
		if (!allowStartAtRealizedItem && position.Offset == 0 && _owner.IsRealized(start))
			start += direction == GeneratorDirection.Forward ? 1 : -1;
		_next = start;
		_direction = direction;
		_running = true;
	}

	public void Stop()
	{
		_running = false;
		_next = -1;
	}

	/// <summary>
	/// The container of the next item, or null past either end. A container made now is not yet in the panel or
	/// prepared: add it to the panel, then call <see cref="PrepareItemContainer"/>.
	/// </summary>
	public DependencyObject GenerateNext(out bool isNewlyRealized)
	{
		if (!_running)
			throw new InvalidOperationException("Call StartAt before GenerateNext.");
		isNewlyRealized = false;
		if (_next < 0 || _next >= _owner.Items.Count)
			return null!;
		var container = _owner.GenerateContainer(_next, out isNewlyRealized) ?? _owner.ContainerFromIndex(_next);
		_next += _direction == GeneratorDirection.Forward ? 1 : -1;
		return container;
	}

	/// <summary>Shows the item of <paramref name="container"/> in it (the container must come from GenerateNext).</summary>
	public void PrepareItemContainer(DependencyObject container)
	{
		if (container == null) throw new ArgumentNullException(nameof(container));
		_owner.PrepareGenerated(container);
	}

	/// <summary>Releases every realized container (and takes it out of the panel).</summary>
	public void RemoveAll()
	{
		foreach (int index in _owner.RealizedIndexes())
			_owner.VirtualizeContainer(index, false, false);
	}

	/// <summary>Releases <paramref name="count"/> realized containers from <paramref name="position"/>.</summary>
	public void Remove(GeneratorPosition position, int count) => Release(position, count, false);

	/// <summary>
	/// Releases <paramref name="count"/> realized containers from <paramref name="position"/> and keeps them to
	/// prepare for other items.
	/// </summary>
	public void Recycle(GeneratorPosition position, int count) => Release(position, count, true);

	void Release(GeneratorPosition position, int count, bool recycle)
	{
		var realized = _owner.RealizedIndexes();
		for (int i = 0; i < count && position.Index + i >= 0 && position.Index + i < realized.Count; i++)
			_owner.VirtualizeContainer(realized[position.Index + i], recycle, false);
	}

	public GeneratorPosition GeneratorPositionFromIndex(int itemIndex)
	{
		var realized = _owner.RealizedIndexes();
		int at = realized.BinarySearch(itemIndex);
		if (at >= 0)
			return new GeneratorPosition(at, 0);
		int before = ~at - 1;
		return before < 0 ? new GeneratorPosition(-1, itemIndex + 1)
			: new GeneratorPosition(before, itemIndex - realized[before]);
	}

	public int IndexFromGeneratorPosition(GeneratorPosition position)
	{
		var realized = _owner.RealizedIndexes();
		if (position.Index == -1)
			return position.Offset - 1;
		if (position.Index < 0 || position.Index >= realized.Count)
			return -1;
		return realized[position.Index] + position.Offset;
	}
}
