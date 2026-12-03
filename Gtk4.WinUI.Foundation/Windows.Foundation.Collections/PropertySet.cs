using System.Collections.Generic;

namespace Windows.Foundation.Collections;

public interface IMapChangedEventArgs<K>
{
	CollectionChange CollectionChange { get; }

	K Key { get; }
}

public delegate void MapChangedEventHandler<K, V>(IObservableMap<K, V> sender, IMapChangedEventArgs<K> @event);

public interface IObservableMap<K, V> : IDictionary<K, V>
{
	event MapChangedEventHandler<K, V> MapChanged;
}

public interface IPropertySet : IObservableMap<string, object>
{
}
