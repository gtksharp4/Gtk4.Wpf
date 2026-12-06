using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A container that shows one <see cref="Child"/> and carries a selection state. On its own it only presents the
/// child and holds <see cref="IsSelected"/>: the selection rules belong to the control that owns the container (for
/// example <see cref="SelectorBar"/>).
/// </summary>
[Markup.ContentProperty(Name = "Child")]
public class ItemContainer : Control
{
	public ItemContainer()
	{
	}

	public static DependencyProperty ChildProperty { get; } = DependencyProperty.Register(
		nameof(Child), typeof(UIElement), typeof(ItemContainer), new PropertyMetadata(null!));

	public static DependencyProperty IsSelectedProperty { get; } = DependencyProperty.Register(
		nameof(IsSelected), typeof(bool), typeof(ItemContainer), new PropertyMetadata(false));

	public UIElement Child
	{
		get => (UIElement)GetValue(ChildProperty);
		set => SetValue(ChildProperty, value);
	}

	public bool IsSelected
	{
		get => (bool)GetValue(IsSelectedProperty);
		set => SetValue(IsSelectedProperty, value);
	}

	UIElement? _presented;

	/// <summary>Shows <paramref name="element"/> in place of the child (a derived container draws its own look).</summary>
	internal void Present(UIElement? element)
	{
		_presented = element;
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, element);
	}

	internal virtual void OnIsSelectedChanged(bool selected)
	{
	}

	internal override IEnumerable<DependencyObject> LogicalChildren =>
		_presented != null ? new DependencyObject[] { _presented } : global::System.Array.Empty<DependencyObject>();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ChildProperty && !UsesOwnVisual)
			Present((UIElement?)value);
		else if (dp == IsSelectedProperty)
			OnIsSelectedChanged((bool)value!);
	}

	/// <summary>True for a derived container whose look replaces the child.</summary>
	internal virtual bool UsesOwnVisual => false;
}
