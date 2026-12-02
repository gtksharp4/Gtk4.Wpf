using System.Collections.Generic;

namespace Windows.Foundation.Collections;

public enum CollectionChange
{
	Reset = 0,
	ItemInserted = 1,
	ItemRemoved = 2,
	ItemChanged = 3,
}

public interface IVectorChangedEventArgs
{
	CollectionChange CollectionChange { get; }

	uint Index { get; }
}

public delegate void VectorChangedEventHandler<T>(IObservableVector<T> sender, IVectorChangedEventArgs @event);

public interface IObservableVector<T> : IList<T>
{
	event VectorChangedEventHandler<T> VectorChanged;
}
