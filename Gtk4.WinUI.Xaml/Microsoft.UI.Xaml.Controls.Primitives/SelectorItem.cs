using System.Linq;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// A container of a <see cref="Selector"/>. <see cref="IsSelected"/> follows the owner's selection and, set directly,
/// changes it. A selected item takes the Fluent selected background (SubtleFillColorSecondaryBrush of the theme)
/// unless the item has a Background of its own. Pointer-over, pressed and focus visuals and the selection indicator
/// pill need the visual states of the templating phase and are not drawn.
/// </summary>
public class SelectorItem : ContentControl
{
	bool _fromOwner;

	protected SelectorItem()
	{
		HorizontalContentAlignment = HorizontalAlignment.Stretch;
		VerticalContentAlignment = VerticalAlignment.Center;
	}

	public static DependencyProperty IsSelectedProperty { get; } = DependencyProperty.Register(
		nameof(IsSelected), typeof(bool), typeof(SelectorItem), new PropertyMetadata(false, OnIsSelectedChanged));

	public bool IsSelected
	{
		get => (bool)GetValue(IsSelectedProperty);
		set => SetValue(IsSelectedProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new PaddedContentControl();

	/// <summary>The owner changed the selection: show it without feeding it back into the owner.</summary>
	internal void SetSelectedFromOwner(bool selected)
	{
		_fromOwner = true;
		try
		{
			IsSelected = selected;
		}
		finally
		{
			_fromOwner = false;
		}
		UpdateVisual();
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == PaddingProperty)
			((PaddedContentControl)Peer).ApplyPadding();
		else if (dp == BackgroundProperty)
			UpdateVisual();
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme)
	{
		base.OnActualThemeChangedCore(theme);
		UpdateVisual();
	}

	static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var item = (SelectorItem)d;
		item.UpdateVisual();
		if (item._fromOwner)
			return;
		if (ItemsControl.ItemsControlFromItemContainer(item) is not Selector owner)
			return;
		int index = owner.IndexFromContainer(item);
		if (index < 0)
			return;
		if (owner.SelectionEnabled)
		{
			var next = new System.Collections.Generic.List<int>(owner.SelectedIndexes);
			if ((bool)e.NewValue)
			{
				// Single mode: the newest selection wins over the one already held.
				if (!owner.AllowsMultipleSelection)
					next.Clear();
				if (!next.Contains(index))
					next.Add(index);
			}
			else
				next.Remove(index);
			owner.SetSelection(next);
		}
		// Whatever the owner decided, the container shows the real selection.
		item.SetSelectedFromOwner(owner.SelectedIndexes.Contains(index));
	}

	void UpdateVisual()
	{
		var peer = (Wpf.Controls.Control)Peer;
		if (IsSelected && !HasLocalValue(BackgroundProperty)
			&& FluentResources.TryGet("SubtleFillColorSecondaryBrush", ActualTheme, out object brush))
			peer.Background = ((Brush)brush).ToWpf();
		else
			peer.Background = Background.ToWpf();
	}
}
