using System.Collections;

namespace Microsoft.UI.Xaml.Interop;

/// <summary>Walks a bindable collection one item at a time.</summary>
public interface IBindableIterator
{
	object Current { get; }

	bool HasCurrent { get; }

	bool MoveNext();
}


/// <summary>A read-only snapshot of a bindable vector.</summary>
public interface IBindableVectorView : IEnumerable
{
	uint Size { get; }

	object GetAt(uint index);

	bool IndexOf(object value, out uint index);
}

/// <summary>
/// A list that tells when it changes. An <c>ItemsSource</c> that implements it keeps the items control in step:
/// <see cref="VectorChanged"/> carries an <c>IVectorChangedEventArgs</c> (insert, remove, change at an index) or
/// anything else, which refreshes the whole list.
/// </summary>
public interface IBindableObservableVector : IList
{
	event BindableVectorChangedEventHandler VectorChanged;
}

public delegate void BindableVectorChangedEventHandler(IBindableObservableVector vector, object e);
