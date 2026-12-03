using System;

namespace Microsoft.UI.Xaml.Data;

/// <summary>
/// Makes an <see cref="ICollectionView"/> over <see cref="Source"/>. With IsSourceGrouped the source is a list of
/// groups: each group is an enumerable of its items, or has them in the property named by ItemsPath (a dotted
/// property path). An <c>ItemsControl.ItemsSource</c> set to the source shows its view. A new view is made whenever
/// Source, IsSourceGrouped or ItemsPath changes.
/// </summary>
public sealed class CollectionViewSource : DependencyObject
{
	public CollectionViewSource()
	{
	}

	public static DependencyProperty IsSourceGroupedProperty { get; } = DependencyProperty.Register(
		nameof(IsSourceGrouped), typeof(bool), typeof(CollectionViewSource), new PropertyMetadata(false));

	public static DependencyProperty ItemsPathProperty { get; } = DependencyProperty.Register(
		nameof(ItemsPath), typeof(PropertyPath), typeof(CollectionViewSource), new PropertyMetadata(null!));

	public static DependencyProperty SourceProperty { get; } = DependencyProperty.Register(
		nameof(Source), typeof(object), typeof(CollectionViewSource), new PropertyMetadata(null!));

	public static DependencyProperty ViewProperty { get; } = DependencyProperty.Register(
		nameof(View), typeof(ICollectionView), typeof(CollectionViewSource), new PropertyMetadata(null!));

	public bool IsSourceGrouped
	{
		get => (bool)GetValue(IsSourceGroupedProperty);
		set => SetValue(IsSourceGroupedProperty, value);
	}

	public PropertyPath ItemsPath
	{
		get => (PropertyPath)GetValue(ItemsPathProperty);
		set => SetValue(ItemsPathProperty, value);
	}

	public object Source
	{
		get => GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}

	/// <summary>The view over the source: null while there is no source.</summary>
	public ICollectionView View => (ICollectionView)GetValue(ViewProperty);

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		base.OnPropertyChangedCore(dp, oldValue, newValue);
		if (dp == SourceProperty || dp == IsSourceGroupedProperty || dp == ItemsPathProperty)
		{
			(GetValue(ViewProperty) as CollectionView)?.Dispose();
			SetValue(ViewProperty, CreateView());
		}
	}

	ICollectionView CreateView()
	{
		var source = Source;
		if (source == null)
			return null!;
		if (source is ICollectionViewFactory factory)
			return factory.CreateView();
		if (source is ICollectionView ready)
			return ready;
		return new CollectionView(source, IsSourceGrouped, ItemsPath?.Path);
	}
}
