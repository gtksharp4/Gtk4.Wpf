namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The InfoBadge of a NavigationViewItem: at the right end of the item row (left of the chevron), and over the
/// top-right corner of the icon while the pane shows only icons. Taking the focus selects the item when the
/// NavigationView has SelectionFollowsFocus Enabled.
/// </summary>
public partial class NavigationViewItem
{
	InfoBadge? _shownBadge;

	public static DependencyProperty InfoBadgeProperty { get; } = DependencyProperty.Register(
		nameof(InfoBadge), typeof(InfoBadge), typeof(NavigationViewItem), new PropertyMetadata(null!));

	public InfoBadge InfoBadge
	{
		get => (InfoBadge)GetValue(InfoBadgeProperty);
		set => SetValue(InfoBadgeProperty, value);
	}

	void InitializeMembers() => GotFocus += (s, e) =>
	{
		if (ReferenceEquals(e.OriginalSource, this))
			Owner?.OnItemFocused(this);
	};

	void ApplyMemberToPeer(DependencyProperty dp, object? value)
	{
#if !GTK4_UWP
		if (dp == InfoBadgeProperty)
			UpdateInfoBadge();
#endif
	}

#if !GTK4_UWP
	void UpdateInfoBadge()
	{
		var badge = InfoBadge;
		if (!ReferenceEquals(_shownBadge, badge))
		{
			if (_shownBadge != null)
				_row.Children.Remove(_shownBadge);
			_shownBadge = badge;
			if (badge != null)
				_row.Children.Add(badge);
		}
		if (badge == null)
			return;
		if (IsCompactMode)
		{
			Grid.SetColumn(badge, 0);
			badge.HorizontalAlignment = HorizontalAlignment.Right;
			badge.VerticalAlignment = VerticalAlignment.Top;
			badge.Margin = new Thickness(0, 4, 4, 0);
		}
		else
		{
			Grid.SetColumn(badge, 1);
			badge.HorizontalAlignment = HorizontalAlignment.Right;
			badge.VerticalAlignment = VerticalAlignment.Center;
			badge.Margin = new Thickness(0, 0, CanExpand ? 36 : 12, 0);
		}
	}
#endif
}
