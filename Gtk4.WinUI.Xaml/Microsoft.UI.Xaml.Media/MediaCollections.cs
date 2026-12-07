using System;
using Microsoft.UI.Xaml;

namespace Microsoft.UI.Xaml.Media;

public sealed class PathFigureCollection : global::System.Collections.Generic.IList<PathFigure>
{
	readonly HookedList<PathFigure> _list;

	public PathFigureCollection()
	{
		_list = new HookedList<PathFigure>(
			(i, item) =>
			{
				ChangeRelay.Attach(item, this);
				ChangeRelay.Raise(this);
			},
			(i, item) =>
			{
				ChangeRelay.Detach(item, this);
				ChangeRelay.Raise(this);
			});
	}

	public int Count => _list.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public PathFigure this[int index]
	{
		get => _list[index];
		set => _list[index] = value;
	}

	public void Add(PathFigure item) => _list.Add(item);

	public void Insert(int index, PathFigure item) => _list.Insert(index, item);

	public void RemoveAt(int index) => _list.RemoveAt(index);

	public bool Remove(PathFigure item) => _list.Remove(item);

	public void Clear() => _list.Clear();

	public int IndexOf(PathFigure item) => _list.IndexOf(item);

	public bool Contains(PathFigure item) => _list.Contains(item);

	public void CopyTo(PathFigure[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

	public global::System.Collections.Generic.IEnumerator<PathFigure> GetEnumerator() => _list.GetEnumerator();

	global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class PathSegmentCollection : global::System.Collections.Generic.IList<PathSegment>
{
	readonly HookedList<PathSegment> _list;

	public PathSegmentCollection()
	{
		_list = new HookedList<PathSegment>(
			(i, item) =>
			{
				ChangeRelay.Attach(item, this);
				ChangeRelay.Raise(this);
			},
			(i, item) =>
			{
				ChangeRelay.Detach(item, this);
				ChangeRelay.Raise(this);
			});
	}

	public int Count => _list.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public PathSegment this[int index]
	{
		get => _list[index];
		set => _list[index] = value;
	}

	public void Add(PathSegment item) => _list.Add(item);

	public void Insert(int index, PathSegment item) => _list.Insert(index, item);

	public void RemoveAt(int index) => _list.RemoveAt(index);

	public bool Remove(PathSegment item) => _list.Remove(item);

	public void Clear() => _list.Clear();

	public int IndexOf(PathSegment item) => _list.IndexOf(item);

	public bool Contains(PathSegment item) => _list.Contains(item);

	public void CopyTo(PathSegment[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

	public global::System.Collections.Generic.IEnumerator<PathSegment> GetEnumerator() => _list.GetEnumerator();

	global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class GeometryCollection : global::System.Collections.Generic.IList<Geometry>
{
	readonly HookedList<Geometry> _list;

	public GeometryCollection()
	{
		_list = new HookedList<Geometry>(
			(i, item) =>
			{
				ChangeRelay.Attach(item, this);
				ChangeRelay.Raise(this);
			},
			(i, item) =>
			{
				ChangeRelay.Detach(item, this);
				ChangeRelay.Raise(this);
			});
	}

	public int Count => _list.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public Geometry this[int index]
	{
		get => _list[index];
		set => _list[index] = value;
	}

	public void Add(Geometry item) => _list.Add(item);

	public void Insert(int index, Geometry item) => _list.Insert(index, item);

	public void RemoveAt(int index) => _list.RemoveAt(index);

	public bool Remove(Geometry item) => _list.Remove(item);

	public void Clear() => _list.Clear();

	public int IndexOf(Geometry item) => _list.IndexOf(item);

	public bool Contains(Geometry item) => _list.Contains(item);

	public void CopyTo(Geometry[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

	public global::System.Collections.Generic.IEnumerator<Geometry> GetEnumerator() => _list.GetEnumerator();

	global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class BrushCollection : global::System.Collections.Generic.IList<Brush>
{
	readonly HookedList<Brush> _list;

	public BrushCollection()
	{
		_list = new HookedList<Brush>(
			(i, item) =>
			{
				ChangeRelay.Attach(item, this);
				ChangeRelay.Raise(this);
			},
			(i, item) =>
			{
				ChangeRelay.Detach(item, this);
				ChangeRelay.Raise(this);
			});
	}

	public int Count => _list.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public Brush this[int index]
	{
		get => _list[index];
		set => _list[index] = value;
	}

	public void Add(Brush item) => _list.Add(item);

	public void Insert(int index, Brush item) => _list.Insert(index, item);

	public void RemoveAt(int index) => _list.RemoveAt(index);

	public bool Remove(Brush item) => _list.Remove(item);

	public void Clear() => _list.Clear();

	public int IndexOf(Brush item) => _list.IndexOf(item);

	public bool Contains(Brush item) => _list.Contains(item);

	public void CopyTo(Brush[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

	public global::System.Collections.Generic.IEnumerator<Brush> GetEnumerator() => _list.GetEnumerator();

	global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
