using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Data;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

public partial class FrameworkElement : UIElement
{
	ResourceDictionary? _resources;
	RoutedEventHandler? _loaded;
	RoutedEventHandler? _unloaded;
	bool _loadedHooked;
	bool _unloadedHooked;
	Thickness _extraMargin;

	protected FrameworkElement()
	{
		HookLayoutOverrides();
	}

	public static DependencyProperty WidthProperty { get; } = DependencyProperty.Register(
		nameof(Width), typeof(double), typeof(FrameworkElement), new PropertyMetadata(double.NaN));

	public static DependencyProperty HeightProperty { get; } = DependencyProperty.Register(
		nameof(Height), typeof(double), typeof(FrameworkElement), new PropertyMetadata(double.NaN));

	public static DependencyProperty MinWidthProperty { get; } = DependencyProperty.Register(
		nameof(MinWidth), typeof(double), typeof(FrameworkElement), new PropertyMetadata(0.0));

	public static DependencyProperty MinHeightProperty { get; } = DependencyProperty.Register(
		nameof(MinHeight), typeof(double), typeof(FrameworkElement), new PropertyMetadata(0.0));

	public static DependencyProperty MaxWidthProperty { get; } = DependencyProperty.Register(
		nameof(MaxWidth), typeof(double), typeof(FrameworkElement), new PropertyMetadata(double.PositiveInfinity));

	public static DependencyProperty MaxHeightProperty { get; } = DependencyProperty.Register(
		nameof(MaxHeight), typeof(double), typeof(FrameworkElement), new PropertyMetadata(double.PositiveInfinity));

	public static DependencyProperty MarginProperty { get; } = DependencyProperty.Register(
		nameof(Margin), typeof(Thickness), typeof(FrameworkElement), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty HorizontalAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalAlignment), typeof(HorizontalAlignment), typeof(FrameworkElement),
		new PropertyMetadata(HorizontalAlignment.Stretch));

	public static DependencyProperty VerticalAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(VerticalAlignment), typeof(VerticalAlignment), typeof(FrameworkElement),
		new PropertyMetadata(VerticalAlignment.Stretch));

	public static DependencyProperty NameProperty { get; } = DependencyProperty.Register(
		nameof(Name), typeof(string), typeof(FrameworkElement), new PropertyMetadata(string.Empty));

	public static DependencyProperty TagProperty { get; } = DependencyProperty.Register(
		nameof(Tag), typeof(object), typeof(FrameworkElement), new PropertyMetadata(null!));

	public static DependencyProperty DataContextProperty { get; } = DependencyProperty.Register(
		nameof(DataContext), typeof(object), typeof(FrameworkElement), new PropertyMetadata(null!));

	public static DependencyProperty RequestedThemeProperty { get; } = DependencyProperty.Register(
		nameof(RequestedTheme), typeof(ElementTheme), typeof(FrameworkElement),
		new PropertyMetadata(ElementTheme.Default));

	public double Width
	{
		get => (double)GetValue(WidthProperty);
		set => SetValue(WidthProperty, value);
	}

	public double Height
	{
		get => (double)GetValue(HeightProperty);
		set => SetValue(HeightProperty, value);
	}

	public double MinWidth
	{
		get => (double)GetValue(MinWidthProperty);
		set => SetValue(MinWidthProperty, value);
	}

	public double MinHeight
	{
		get => (double)GetValue(MinHeightProperty);
		set => SetValue(MinHeightProperty, value);
	}

	public double MaxWidth
	{
		get => (double)GetValue(MaxWidthProperty);
		set => SetValue(MaxWidthProperty, value);
	}

	public double MaxHeight
	{
		get => (double)GetValue(MaxHeightProperty);
		set => SetValue(MaxHeightProperty, value);
	}

	public Thickness Margin
	{
		get => (Thickness)GetValue(MarginProperty);
		set => SetValue(MarginProperty, value);
	}

	public HorizontalAlignment HorizontalAlignment
	{
		get => (HorizontalAlignment)GetValue(HorizontalAlignmentProperty);
		set => SetValue(HorizontalAlignmentProperty, value);
	}

	public VerticalAlignment VerticalAlignment
	{
		get => (VerticalAlignment)GetValue(VerticalAlignmentProperty);
		set => SetValue(VerticalAlignmentProperty, value);
	}

	public string Name
	{
		get => (string)GetValue(NameProperty);
		set => SetValue(NameProperty, value);
	}

	public object Tag
	{
		get => GetValue(TagProperty);
		set => SetValue(TagProperty, value);
	}

	public object DataContext
	{
		get => ResolveDataContext(this)!;
		set => SetValue(DataContextProperty, value);
	}

	public ElementTheme RequestedTheme
	{
		get => (ElementTheme)GetValue(RequestedThemeProperty);
		set => SetValue(RequestedThemeProperty, value);
	}

	public double ActualWidth => Peer.ActualWidth;

	public double ActualHeight => Peer.ActualHeight;

	public ResourceDictionary Resources
	{
		get => _resources ??= new ResourceDictionary();
		set => _resources = value;
	}

	public DependencyObject Parent => ParentCore!;

	public event RoutedEventHandler Loaded
	{
		add
		{
			_loaded += value;
			EnsureLoadedHook();
		}
		remove => _loaded -= value;
	}

	public event RoutedEventHandler Unloaded
	{
		add
		{
			_unloaded += value;
			if (_unloadedHooked) return;
			_unloadedHooked = true;
			Peer.Unloaded += (s, e) => _unloaded?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
		}
		remove => _unloaded -= value;
	}

	internal DependencyObject? ParentCore { get; private set; }

	/// <summary>The local DataContext of <paramref name="start"/> or of its nearest ancestor that has one.</summary>
	internal static object? ResolveDataContext(DependencyObject? start)
	{
		for (var node = start as FrameworkElement; node != null; node = node.ParentCore as FrameworkElement)
		{
			if (node.HasLocalValue(DataContextProperty))
				return node.GetValue(DataContextProperty);
		}
		return null;
	}

	/// <summary>The resources set on this element, or null when none were created.</summary>
	internal ResourceDictionary? ResourcesIfCreated => _resources;

	/// <summary>Records the logical parent and re-resolves the bindings that depend on the inherited DataContext.</summary>
	internal void SetParentCore(DependencyObject? parent)
	{
		if (ReferenceEquals(ParentCore, parent))
			return;
		ParentCore = parent;
		RefreshBindings();
		RefreshActualTheme();
		RaiseDataContextChanged();
		if (parent != null)
			RefreshStylesInSubtree();
	}

	/// <summary>Pushes <see cref="Margin"/> plus any extra margin a parent layout adds to the peer.</summary>
	internal void SetExtraMargin(Thickness extra)
	{
		_extraMargin = extra;
		Peer.Margin = new Wpf.Thickness(
			Margin.Left + extra.Left, Margin.Top + extra.Top, Margin.Right + extra.Right, Margin.Bottom + extra.Bottom);
		Peer.InvalidateMeasure();
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == WidthProperty) Peer.Width = (double)value!;
		else if (dp == HeightProperty) Peer.Height = (double)value!;
		else if (dp == MinWidthProperty) Peer.MinWidth = (double)value!;
		else if (dp == MinHeightProperty) Peer.MinHeight = (double)value!;
		else if (dp == MaxWidthProperty) Peer.MaxWidth = (double)value!;
		else if (dp == MaxHeightProperty) Peer.MaxHeight = (double)value!;
		else if (dp == MarginProperty) SetExtraMargin(_extraMargin);
		else if (dp == HorizontalAlignmentProperty) Peer.HorizontalAlignment = ((HorizontalAlignment)value!).ToWpf();
		else if (dp == VerticalAlignmentProperty) Peer.VerticalAlignment = ((VerticalAlignment)value!).ToWpf();
		else if (dp == FlowDirectionProperty) ApplyFlowDirection(value);
		else if (dp == DataContextProperty) { RefreshBindingsInSubtree(); RaiseDataContextChanged(); }
		else if (dp == RequestedThemeProperty) { RefreshActualTheme(); ApplyThemeForeground(); }
		else if (dp == StyleProperty) RefreshStyle();
		else if (dp == AllowFocusOnInteractionProperty) ApplyAllowFocusOnInteraction((bool)value!);
	}

	public object FindName(string name)
	{
		if (name == null) throw new ArgumentNullException(nameof(name));
		return FindNameRealizing(this, name)!;
	}

	/// <summary>
	/// <see cref="FindNameIn"/>, realizing a deferred (<c>x:Load</c>) element when the name finds its placeholder, as
	/// <c>FindName</c>, a visual state setter and a storyboard target do in WinUI.
	/// </summary>
	internal static object? FindNameRealizing(DependencyObject node, string name)
	{
		var found = FindNameIn(node, name);
		return found is FrameworkElement element ? Markup.GtkDeferredRuntime.Realize(element) : found;
	}

	internal static object? FindNameIn(DependencyObject node, string name)
	{
		if (node is FrameworkElement fe && fe.Name == name)
			return fe;
		IEnumerable<DependencyObject> children = node switch
		{
			Microsoft.UI.Xaml.Controls.Control { IsTemplated: true } control => control.ContentChildren,
			UIElement element => element.LogicalChildren,
			_ => Array.Empty<DependencyObject>(),
		};
		foreach (var child in children)
		{
			var found = FindNameIn(child, name);
			if (found != null)
				return found;
		}
		return null;
	}

	public void SetBinding(DependencyProperty dp, BindingBase binding) =>
		BindingOperations.SetBinding(this, dp, binding);

	internal void RefreshBindings() => RefreshBindingsInSubtree();

	void RefreshBindingsInSubtree()
	{
		BindingOperations.Refresh(this);
		foreach (var child in LogicalChildren)
			if (child is FrameworkElement fe)
				fe.RefreshBindingsInSubtree();
	}
}
