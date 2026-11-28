using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace System.Windows.Controls;

// SharedSizeGroup: tracks with the same group name under one Grid.IsSharedSizeScope element size alike. Gtk.Grid has
// no per-track size, so on GTK the single-span children of the shared tracks join a Gtk.SizeGroup per (scope, axis,
// name); the managed layout takes the group's largest track, and ActualWidth/ActualHeight of a mapped grid reads the
// group's live natural size. Spanning children are left out, as WPF leaves them out of Auto sizing.
public partial class Grid
{
	sealed class SharedGroup
	{
		public Gtk.SizeGroup? SizeGroup;
		public readonly List<WeakReference<Grid>> Grids = new List<WeakReference<Grid>>();
	}

	sealed class SharedScope
	{
		public readonly Dictionary<(bool Horizontal, string Name), SharedGroup> Groups =
			new Dictionary<(bool, string), SharedGroup>();
	}

	static readonly ConditionalWeakTable<DependencyObject, SharedScope> _sharedScopes =
		new ConditionalWeakTable<DependencyObject, SharedScope>();

	UIElement? _scopeElement;
	List<(SharedGroup Group, bool Horizontal, string Name)>? _sharedRegistrations;
	List<(Gtk.SizeGroup Group, Gtk.Widget Widget)>? _sharedWidgets;

	static void OnIsSharedSizeScopeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is not UIElement element) return;
		foreach (var descendant in LifecycleBroadcaster.EnumeratePreOrder(element))
			if (descendant is Grid grid) grid.RefreshSharedSize();
	}

	// The nearest element (this grid included) with IsSharedSizeScope, up the logical then visual tree.
	UIElement? FindSharedScope()
	{
		for (UIElement? e = this; e != null; e = e.LogicalParent ?? VisualTreeHelper.GetParent(e) as UIElement)
			if (GetIsSharedSizeScope(e)) return e;
		return null;
	}

	static string? GroupName(DefinitionBase definition)
	{
		var name = definition.SharedSizeGroup;
		return string.IsNullOrEmpty(name) ? null : name;
	}

	bool HasSharedDefinitions()
	{
		foreach (var c in ColumnDefinitions) if (GroupName(c) != null) return true;
		foreach (var r in RowDefinitions) if (GroupName(r) != null) return true;
		return false;
	}

	bool IsShared(DefinitionBase definition) => _scopeElement != null && GroupName(definition) != null;

	// A star track in a shared group sizes to content, as in WPF.
	GridLength EffectiveWidth(int index)
	{
		var definition = ColumnDefinitions[index];
		return definition.Width.IsStar && IsShared(definition) ? GridLength.Auto : definition.Width;
	}

	GridLength EffectiveHeight(int index)
	{
		var definition = RowDefinitions[index];
		return definition.Height.IsStar && IsShared(definition) ? GridLength.Auto : definition.Height;
	}

	// Re-reads the scope when the grid moved under a different one (cheap when nothing changed).
	void EnsureSharedScope()
	{
		if (_scopeElement == null && !HasSharedDefinitions()) return;
		if (!ReferenceEquals(FindSharedScope(), _scopeElement)) RefreshSharedSize();
	}

	/// <summary>Re-applies the grouping after the scope, a group name, a track or a child changed.</summary>
	internal bool RefreshSharedSize()
	{
		bool hadSharing = _sharedRegistrations != null || _sharedWidgets != null;
		DetachShared();
		_scopeElement = HasSharedDefinitions() ? FindSharedScope() : null;
		if (_scopeElement != null) AttachShared(_scopeElement);
		if (!hadSharing && _scopeElement == null) return false;
		ReapplyTracks();
		return true;
	}

	void AttachShared(UIElement scope)
	{
		var scopeData = _sharedScopes.GetOrCreateValue(scope);
		_sharedRegistrations = new List<(SharedGroup, bool, string)>();
		_sharedWidgets = new List<(Gtk.SizeGroup, Gtk.Widget)>();
		AttachAxis(scopeData, true, ColumnDefinitions.Count, i => GroupName(ColumnDefinitions[i]));
		AttachAxis(scopeData, false, RowDefinitions.Count, i => GroupName(RowDefinitions[i]));
	}

	void AttachAxis(SharedScope scopeData, bool horizontal, int count, Func<int, string?> nameOf)
	{
		for (int i = 0; i < count; i++)
		{
			var name = nameOf(i);
			if (name == null) continue;
			var key = (horizontal, name);
			if (!scopeData.Groups.TryGetValue(key, out var group))
				scopeData.Groups[key] = group = new SharedGroup();
			if (!_sharedRegistrations!.Exists(r => ReferenceEquals(r.Group, group)))
			{
				group.Grids.Add(new WeakReference<Grid>(this));
				_sharedRegistrations.Add((group, horizontal, name));
			}
			if (_grid == null) continue;
			foreach (UIElement child in Children)
			{
				if (child.Visibility == Visibility.Collapsed || SingleSpanIndex(child, horizontal, count) != i)
					continue;
				group.SizeGroup ??= new Gtk.SizeGroup(horizontal
					? Gtk.SizeGroupMode.Horizontal : Gtk.SizeGroupMode.Vertical);
				group.SizeGroup.AddWidget(child.Widget);
				_sharedWidgets!.Add((group.SizeGroup, child.Widget));
			}
		}
	}

	// The track index of a child that does not span on the axis, otherwise -1.
	int SingleSpanIndex(UIElement child, bool horizontal, int count)
	{
		if (count == 0) return -1;
		int span = horizontal ? GetColumnSpan(child) : GetRowSpan(child);
		if (span > 1) return -1;
		return Math.Max(0, Math.Min(horizontal ? GetColumn(child) : GetRow(child), count - 1));
	}

	void DetachShared()
	{
		if (_sharedWidgets != null)
			foreach (var (group, widget) in _sharedWidgets)
				group.RemoveWidget(widget);
		if (_sharedRegistrations != null)
		{
			foreach (var (group, horizontal, name) in _sharedRegistrations)
			{
				group.Grids.RemoveAll(w => !w.TryGetTarget(out var g) || ReferenceEquals(g, this));
				if (group.Grids.Count == 0 && _scopeElement != null
					&& _sharedScopes.TryGetValue(_scopeElement, out var scopeData))
					scopeData.Groups.Remove((horizontal, name));
			}
		}
		_sharedRegistrations = null;
		_sharedWidgets = null;
	}

	// The largest size any member track of the group wants; live reads GTK's natural size, otherwise DesiredSize.
	static double GroupSize(UIElement scope, bool horizontal, string name, bool live)
	{
		double size = 0;
		if (!_sharedScopes.TryGetValue(scope, out var scopeData)
			|| !scopeData.Groups.TryGetValue((horizontal, name), out var group))
			return size;
		foreach (var weak in group.Grids)
			if (weak.TryGetTarget(out var member) && ReferenceEquals(member.FindSharedScope(), scope))
				size = Math.Max(size, member.OwnGroupSize(horizontal, name, live));
		return size;
	}

	double OwnGroupSize(bool horizontal, string name, bool live)
	{
		double size = 0;
		int count = horizontal ? ColumnDefinitions.Count : RowDefinitions.Count;
		for (int i = 0; i < count; i++)
		{
			DefinitionBase definition = horizontal ? ColumnDefinitions[i] : RowDefinitions[i];
			if (GroupName(definition) != name) continue;
			var length = horizontal ? ColumnDefinitions[i].Width : RowDefinitions[i].Height;
			double min = horizontal ? ColumnDefinitions[i].MinWidth : RowDefinitions[i].MinHeight;
			double max = horizontal ? ColumnDefinitions[i].MaxWidth : RowDefinitions[i].MaxHeight;
			double track = length.IsAbsolute ? length.Value : 0;
			foreach (UIElement child in Children)
			{
				if (child.Visibility == Visibility.Collapsed || SingleSpanIndex(child, horizontal, count) != i)
					continue;
				double wanted = live ? NaturalSize(child, horizontal)
					: horizontal ? child.DesiredSize.Width : child.DesiredSize.Height;
				track = Math.Max(track, wanted);
			}
			size = Math.Max(size, Math.Max(min, Math.Min(track, max)));
		}
		return size;
	}

	static double NaturalSize(UIElement child, bool horizontal)
	{
		if (!child.HasBackingWidget) return 0;
		child.Widget.Measure(horizontal ? Gtk.Orientation.Horizontal : Gtk.Orientation.Vertical, -1,
			out _, out int natural, out _, out _);
		return natural;
	}

	// The live shared size of a track of a mapped grid, or null when the stored arranged size applies.
	internal double? LiveSharedSize(DefinitionBase definition, bool horizontal)
	{
		var name = GroupName(definition);
		if (name == null || _scopeElement == null || _grid == null || !_grid.IsMapped) return null;
		return GroupSize(_scopeElement, horizontal, name, live: true);
	}

	// Lifts the group's largest size onto this grid's shared tracks (the managed Measure/Arrange).
	void ApplySharedSizes(double[] sizes, int count, bool isColumn)
	{
		if (_scopeElement == null) return;
		for (int i = 0; i < count && i < (isColumn ? ColumnDefinitions.Count : RowDefinitions.Count); i++)
		{
			DefinitionBase definition = isColumn ? ColumnDefinitions[i] : RowDefinitions[i];
			var name = GroupName(definition);
			if (name != null)
				sizes[i] = Math.Max(sizes[i], GroupSize(_scopeElement, isColumn, name, live: false));
		}
	}

	internal void OnChildCollapsedChanged()
	{
		if (_scopeElement != null) RefreshSharedSize();
	}

	void OnSharedSizeLoaded(object sender, RoutedEventArgs e) => RefreshSharedSize();

	void OnSharedSizeUnloaded(object sender, RoutedEventArgs e)
	{
		bool hadSharing = _sharedRegistrations != null || _sharedWidgets != null;
		DetachShared();
		_scopeElement = null;
		if (hadSharing) ReapplyTracks();
	}
}
