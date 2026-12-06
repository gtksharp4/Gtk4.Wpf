
using Microsoft.UI.Xaml.Interop;
using Windows.Foundation.Collections;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// An <c>ItemsSource</c> that implements <see cref="IBindableObservableVector"/> keeps the items in step: its
/// <c>VectorChanged</c> event carries an <see cref="IVectorChangedEventArgs"/> (insert, remove and change at an index
/// are applied one by one) or any other argument, which re-reads the whole source.
/// </summary>
public sealed partial class ItemCollection
{
	BindableVectorChangedEventHandler? _bindableHandler;

	void AttachBindable(object source)
	{
		_bindableHandler = OnBindableChanged;
		((IBindableObservableVector)source).VectorChanged += _bindableHandler;
	}

	void DetachBindable()
	{
		if (_source is IBindableObservableVector vector && _bindableHandler != null)
			vector.VectorChanged -= _bindableHandler;
		_bindableHandler = null;
	}

	void OnBindableChanged(IBindableObservableVector sender, object e)
	{
		if (e is not IVectorChangedEventArgs args)
		{
			Resync();
			return;
		}
		int index = (int)args.Index;
		switch (args.CollectionChange)
		{
			case CollectionChange.ItemInserted when index <= _items.Count && index < sender.Count:
				_items.Insert(index, sender[index]!);
				Raise(CollectionChange.ItemInserted, index);
				break;
			case CollectionChange.ItemRemoved when index < _items.Count:
				_items.RemoveAt(index);
				Raise(CollectionChange.ItemRemoved, index);
				break;
			case CollectionChange.ItemChanged when index < _items.Count && index < sender.Count:
				_items[index] = sender[index]!;
				Raise(CollectionChange.ItemChanged, index);
				break;
			default:
				Resync();
				break;
		}
	}
}
