namespace System.Windows.Navigation;

/// <summary>
/// The journal properties shared by <see cref="Controls.Frame"/> and <see cref="NavigationWindow"/>: one
/// registration that both add themselves to as owner, so a style or binding written for one fits the other.
/// </summary>
internal static class JournalNavigationScope
{
	internal static readonly DependencyPropertyKey BackStackKey = DependencyProperty.RegisterReadOnly(
		"BackStack", typeof(System.Collections.IEnumerable), typeof(JournalNavigationScope),
		new PropertyMetadata(null));

	internal static readonly DependencyPropertyKey ForwardStackKey = DependencyProperty.RegisterReadOnly(
		"ForwardStack", typeof(System.Collections.IEnumerable), typeof(JournalNavigationScope),
		new PropertyMetadata(null));

	internal static readonly DependencyPropertyKey CanGoBackKey = DependencyProperty.RegisterReadOnly(
		"CanGoBack", typeof(bool), typeof(JournalNavigationScope), new PropertyMetadata(false));

	internal static readonly DependencyPropertyKey CanGoForwardKey = DependencyProperty.RegisterReadOnly(
		"CanGoForward", typeof(bool), typeof(JournalNavigationScope), new PropertyMetadata(false));

	// Copies the service's journal state into the four properties of the host.
	internal static void Update(DependencyObject host, NavigationService service)
	{
		host.SetValue(BackStackKey, service.BackStack);
		host.SetValue(ForwardStackKey, service.ForwardStack);
		host.SetValue(CanGoBackKey, service.CanGoBack);
		host.SetValue(CanGoForwardKey, service.CanGoForward);
	}
}
