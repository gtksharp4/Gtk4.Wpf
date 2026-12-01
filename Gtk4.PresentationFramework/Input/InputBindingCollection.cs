using System.Collections.ObjectModel;

namespace System.Windows.Input;

/// <summary>
/// A strongly-typed collection of <see cref="InputBinding"/> objects attached to a
/// <see cref="System.Windows.UIElement"/> via <see cref="System.Windows.UIElement.InputBindings"/>.
/// The owning element is each binding's inheritance context, so bindings on the binding's properties
/// (<c>Command="{Binding ...}"</c>) see that element's DataContext and ancestors, as in WPF.
/// </summary>
public sealed class InputBindingCollection : Collection<InputBinding>
{
	readonly DependencyObject? _owner;

	/// <summary>Creates an empty collection with no owner.</summary>
	public InputBindingCollection() { }

	internal InputBindingCollection(DependencyObject owner) => _owner = owner;

	/// <inheritdoc/>
	protected override void InsertItem(int index, InputBinding item)
	{
		if (item == null) throw new ArgumentNullException(nameof(item));
		base.InsertItem(index, item);
		Adopt(item);
	}

	/// <inheritdoc/>
	protected override void SetItem(int index, InputBinding item)
	{
		if (item == null) throw new ArgumentNullException(nameof(item));
		var old = this[index];
		base.SetItem(index, item);
		Release(old);
		Adopt(item);
	}

	/// <inheritdoc/>
	protected override void RemoveItem(int index)
	{
		var old = this[index];
		base.RemoveItem(index);
		Release(old);
	}

	/// <inheritdoc/>
	protected override void ClearItems()
	{
		var old = new InputBinding[Count];
		CopyTo(old, 0);
		base.ClearItems();
		foreach (var item in old) Release(item);
	}

	void Adopt(InputBinding item)
	{
		if (_owner != null && !item.IsFrozen) item.AddContextHolder(_owner);
	}

	void Release(InputBinding item)
	{
		if (_owner != null && ReferenceEquals(item.InheritanceContext, _owner)) item.InheritanceContext = null;
	}
}
