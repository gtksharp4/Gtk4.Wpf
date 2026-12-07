namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The template part of a navigation item that shows its icon, content and badge. A template of the presenter reads
/// <see cref="Icon"/>, <see cref="InfoBadge"/> and the widths of <see cref="TemplateSettings"/> with TemplateBinding.
/// <see cref="TemplateSettings"/> is filled from the compact pane length (48 until <c>UpdateCompactPaneLength</c> says
/// otherwise).
/// </summary>
public class NavigationViewItemPresenter : ContentControl
{
	const double DefaultCompactPaneLength = 48;

#if !GTK4_UWP
	readonly NavigationViewItemPresenterTemplateSettings _templateSettings =
		new NavigationViewItemPresenterTemplateSettings();
#endif

	public NavigationViewItemPresenter()
	{
		UpdateCompactPaneLength(DefaultCompactPaneLength);
#if !GTK4_UWP
		SetValue(TemplateSettingsProperty, _templateSettings);
#endif
		Loaded += (s, e) => FollowNavigationView();
		Unloaded += (s, e) => StopFollowing();
	}

	NavigationView? _view;
	long _viewToken;

	void FollowNavigationView()
	{
		StopFollowing();
		for (DependencyObject? p = ParentCore; p != null; p = (p as FrameworkElement)?.ParentCore)
			if (p is NavigationView view)
			{
				_view = view;
				_viewToken = view.RegisterPropertyChangedCallback(NavigationView.CompactPaneLengthProperty,
					(o, dp) => UpdateCompactPaneLength(view.CompactPaneLength));
				UpdateCompactPaneLength(view.CompactPaneLength);
				return;
			}
	}

	void StopFollowing()
	{
		_view?.UnregisterPropertyChangedCallback(NavigationView.CompactPaneLengthProperty, _viewToken);
		_view = null;
	}

	public static DependencyProperty IconProperty { get; } = DependencyProperty.Register(
		nameof(Icon), typeof(IconElement), typeof(NavigationViewItemPresenter), new PropertyMetadata(null!));

	public static DependencyProperty InfoBadgeProperty { get; } = DependencyProperty.Register(
		nameof(InfoBadge), typeof(InfoBadge), typeof(NavigationViewItemPresenter), new PropertyMetadata(null!));

	public static DependencyProperty TemplateSettingsProperty { get; } = DependencyProperty.Register(
		nameof(TemplateSettings), typeof(NavigationViewItemPresenterTemplateSettings),
		typeof(NavigationViewItemPresenter), new PropertyMetadata(null!));

	public IconElement Icon
	{
		get => (IconElement)GetValue(IconProperty);
		set => SetValue(IconProperty, value);
	}

	public InfoBadge InfoBadge
	{
		get => (InfoBadge)GetValue(InfoBadgeProperty);
		set => SetValue(InfoBadgeProperty, value);
	}

	public NavigationViewItemPresenterTemplateSettings TemplateSettings =>
		(NavigationViewItemPresenterTemplateSettings)GetValue(TemplateSettingsProperty);

	/// <summary>Sets the icon column widths from the compact pane length of the owning navigation view.</summary>
	internal void UpdateCompactPaneLength(double compactPaneLength)
	{
#if !GTK4_UWP
		_templateSettings.IconWidth = compactPaneLength;
		_templateSettings.SmallerIconWidth = global::System.Math.Max(0, compactPaneLength - 8);
#endif
	}
}
