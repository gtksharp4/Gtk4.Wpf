using System;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Drag regions and TemplateSettings of the TitleBar. IsDragRegion decides, per element, whether a press on it drags
/// the window (true) or reaches the element (false); with no value a control inside the title bar keeps its input and
/// anything else drags. The window re-reads the regions when the value changes (AutoRefreshDragRegions) or on
/// RecomputeDragRegions.
/// </summary>
public partial class TitleBar
{
	readonly TitleBarTemplateSettings _templateSettings = new TitleBarTemplateSettings();

	public static DependencyProperty AutoRefreshDragRegionsProperty { get; } = DependencyProperty.Register(
		nameof(AutoRefreshDragRegions), typeof(bool), typeof(TitleBar), new PropertyMetadata(true));

	public static DependencyProperty IsDragRegionProperty { get; } = DependencyProperty.RegisterAttached(
		"IsDragRegion", typeof(bool?), typeof(TitleBar), new PropertyMetadata(null!, OnIsDragRegionChanged));

	public static DependencyProperty TemplateSettingsProperty { get; } = DependencyProperty.Register(
		nameof(TemplateSettings), typeof(TitleBarTemplateSettings), typeof(TitleBar), new PropertyMetadata(null!));

	/// <summary>Whether a change of IsDragRegion on a child re-reads the drag regions at once (default true).</summary>
	public bool AutoRefreshDragRegions
	{
		get => (bool)GetValue(AutoRefreshDragRegionsProperty);
		set => SetValue(AutoRefreshDragRegionsProperty, value);
	}

	public TitleBarTemplateSettings TemplateSettings => _templateSettings;

	public static bool? GetIsDragRegion(UIElement element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		return (bool?)element.GetValue(IsDragRegionProperty);
	}

	public static void SetIsDragRegion(UIElement element, bool? value)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		element.SetValue(IsDragRegionProperty, value!);
	}

	/// <summary>Re-reads the drag regions of every window whose content extends into the title bar.</summary>
	public void RecomputeDragRegions() => RefreshWindows();

	static void OnIsDragRegionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		for (var node = d as FrameworkElement; node != null; node = node.ParentCore as FrameworkElement)
			if (node is TitleBar bar)
			{
				if (bar.AutoRefreshDragRegions)
					RefreshWindows();
				return;
			}
		RefreshWindows();
	}

	static void RefreshWindows()
	{
		foreach (var window in WindowRegistry.Live())
			window.RefreshCaption();
	}

	void ApplyMemberToPeer(DependencyProperty dp, object? value)
	{
		if (dp == IconSourceProperty)
			_templateSettings.IconElement = (IconSourceElements.Create((IconSource)value!) as IconElement)!;
	}
}
