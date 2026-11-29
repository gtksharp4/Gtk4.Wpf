using System.Collections.ObjectModel;

namespace System.Windows;

public partial class ResourceDictionary
{
	// A Type-keyed Style added to an element's dictionary may now apply to elements already below it.
	void NotifyImplicitStyleKey(object? key)
	{
		if (key is Type) RefreshImplicitStyles();
	}

	// Refreshes the subtree of the owner element, or every open window for Application.Resources.
	void RefreshImplicitStyles()
	{
		if (Owner is FrameworkElement owner)
		{
			owner.RefreshImplicitStylesInSubtree();
			return;
		}
		var app = Application.Current;
		if (Owner == null && app != null && ReferenceEquals(app.Resources, this))
			foreach (Window window in app.Windows)
				window.RefreshImplicitStylesInSubtree();
	}

	// Adding or removing a merged dictionary can add or drop any Type-keyed style (theme switch).
	sealed class MergedDictionaryList : Collection<ResourceDictionary>
	{
		readonly ResourceDictionary _owner;

		public MergedDictionaryList(ResourceDictionary owner) => _owner = owner;

		protected override void InsertItem(int index, ResourceDictionary item)
		{
			base.InsertItem(index, item);
			_owner.RefreshImplicitStyles();
		}

		protected override void SetItem(int index, ResourceDictionary item)
		{
			base.SetItem(index, item);
			_owner.RefreshImplicitStyles();
		}

		protected override void RemoveItem(int index)
		{
			base.RemoveItem(index);
			_owner.RefreshImplicitStyles();
		}

		protected override void ClearItems()
		{
			base.ClearItems();
			_owner.RefreshImplicitStyles();
		}
	}
}
