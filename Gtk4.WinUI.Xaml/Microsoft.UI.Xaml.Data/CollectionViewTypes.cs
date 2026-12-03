using System;
using Windows.Foundation;
using Windows.Foundation.Collections;

namespace Microsoft.UI.Xaml.Data;

/// <summary>The outcome of loading more items.</summary>
public struct LoadMoreItemsResult
{
	public uint Count;

	public LoadMoreItemsResult(uint _Count)
	{
		Count = _Count;
	}

	public static bool operator ==(LoadMoreItemsResult left, LoadMoreItemsResult right) => left.Count == right.Count;

	public static bool operator !=(LoadMoreItemsResult left, LoadMoreItemsResult right) => left.Count != right.Count;

	public bool Equals(LoadMoreItemsResult other) => Count == other.Count;

	public override bool Equals(object? obj) => obj is LoadMoreItemsResult other && Equals(other);

	public override int GetHashCode() => Count.GetHashCode();
}

/// <summary>A source that loads more items on demand.</summary>
public interface ISupportIncrementalLoading
{
	bool HasMoreItems { get; }

	IAsyncOperation<LoadMoreItemsResult> LoadMoreItemsAsync(uint count);
}

public sealed class CurrentChangingEventArgs
{
	public CurrentChangingEventArgs()
	{
		IsCancelable = true;
	}

	public CurrentChangingEventArgs(bool isCancelable)
	{
		IsCancelable = isCancelable;
	}

	public bool Cancel { get; set; }

	public bool IsCancelable { get; }
}

public delegate void CurrentChangingEventHandler(object sender, CurrentChangingEventArgs e);

/// <summary>A group of a grouped collection view: the group object and its items.</summary>
public interface ICollectionViewGroup
{
	object Group { get; }

	IObservableVector<object> GroupItems { get; }
}

/// <summary>A source that makes its own collection view.</summary>
public interface ICollectionViewFactory
{
	ICollectionView CreateView();
}

/// <summary>A view over a collection: the items in order (flattened when grouped), groups, and a current item.</summary>
public interface ICollectionView : IObservableVector<object>
{
	IObservableVector<object> CollectionGroups { get; }

	object CurrentItem { get; }

	int CurrentPosition { get; }

	bool HasMoreItems { get; }

	bool IsCurrentAfterLast { get; }

	bool IsCurrentBeforeFirst { get; }

	event EventHandler<object> CurrentChanged;

	event CurrentChangingEventHandler CurrentChanging;

	bool MoveCurrentTo(object item);

	bool MoveCurrentToPosition(int index);

	bool MoveCurrentToFirst();

	bool MoveCurrentToLast();

	bool MoveCurrentToNext();

	bool MoveCurrentToPrevious();

	IAsyncOperation<LoadMoreItemsResult> LoadMoreItemsAsync(uint count);
}
