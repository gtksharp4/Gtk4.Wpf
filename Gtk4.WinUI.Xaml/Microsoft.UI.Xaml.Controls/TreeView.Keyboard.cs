using System.Linq;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Keyboard use of a TreeView: Up, Down, Home and End move the keyboard row (focus only, the selection stays);
/// Right expands a collapsed parent or moves into its first child, Left collapses an expanded parent or moves to the
/// parent; Enter and Space invoke the row as a tap does.
/// </summary>
public partial class TreeView
{
	TreeViewNode? _keyNode;

	/// <summary>The node the keyboard is on, or null.</summary>
	internal TreeViewNode? KeyNode => _keyNode != null && _visible.Contains(_keyNode) ? _keyNode : null;

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (!e.Handled)
			e.Handled = HandleKey(e.Key);
	}

	internal bool HandleKey(VirtualKey key)
	{
		if (_visible.Count == 0 || !IsEnabled)
			return false;
		var current = KeyNode ?? _selected.FirstOrDefault(_visible.Contains) ?? null;
		int index = current == null ? -1 : _visible.IndexOf(current);
		switch (key)
		{
			case VirtualKey.Down:
				MoveKeyTo(_visible[global::System.Math.Min(_visible.Count - 1, index + 1)]);
				return true;
			case VirtualKey.Up:
				MoveKeyTo(_visible[global::System.Math.Max(0, index - 1)]);
				return true;
			case VirtualKey.Home:
				MoveKeyTo(_visible[0]);
				return true;
			case VirtualKey.End:
				MoveKeyTo(_visible[_visible.Count - 1]);
				return true;
		}
		if (current == null)
			return false;
		bool parent = current.HasChildren || current.HasUnrealizedChildren;
		switch (key)
		{
			case VirtualKey.Right:
				if (parent && !current.IsExpanded)
					current.IsExpanded = true;
				else if (parent && current.HasChildren)
					MoveKeyTo(current.Children[0]);
				return true;
			case VirtualKey.Left:
				if (parent && current.IsExpanded)
					current.IsExpanded = false;
				else if (current.Parent is { IsHiddenRoot: false } owner)
					MoveKeyTo(owner);
				return true;
			case VirtualKey.Enter:
			case VirtualKey.Space:
				InvokeNode(current);
				return true;
			default:
				return false;
		}
	}

	void MoveKeyTo(TreeViewNode node)
	{
		if (_keyNode != null && _containers.TryGetValue(_keyNode, out var old))
			old.KeyFocused = false;
		_keyNode = node;
		if (_containers.TryGetValue(node, out var item))
			item.KeyFocused = true;
	}
}
