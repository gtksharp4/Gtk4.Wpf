using System;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;
using ShellApp.Views;

namespace ShellApp
{
	/// <summary>The shell: a navigation view around the content frame, with back navigation through the system back button.</summary>
	public sealed partial class ShellPage : Page
	{
		bool _syncing;

		EventHandler<BackRequestedEventArgs> _backRequested;

		public Frame ContentFrame => NavFrame;

		public ShellPage()
		{
			InitializeComponent();
			NavFrame.Navigated += OnNavigated;
			_backRequested = OnBackRequested;
			SystemNavigationManager.GetForCurrentView().BackRequested += _backRequested;
			Unloaded += (s, e) => SystemNavigationManager.GetForCurrentView().BackRequested -= _backRequested;
		}

		protected override void OnNavigatedTo(NavigationEventArgs e)
		{
			bool restore = e.Parameter is bool b && b;
			if (!restore)
			{
				SessionState.Reset();
			}
			if (!(restore && SessionState.Restore(this)))
			{
				NavFrame.Navigate(typeof(HomePage));
			}
		}

		void OnSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
		{
			if (_syncing)
			{
				return;
			}
			Type target = args.IsSettingsSelected
				? typeof(SettingsPage)
				: (args.SelectedItemContainer?.Tag as string) == "Items" ? typeof(MasterDetailPage) : typeof(HomePage);
			if (NavFrame.CurrentSourcePageType != target)
			{
				NavFrame.Navigate(target);
			}
		}

		void OnNavigated(object sender, NavigationEventArgs e)
		{
			_syncing = true;
			try
			{
				if (e.SourcePageType == typeof(SettingsPage))
				{
					NavView.SelectedItem = NavView.SettingsItem;
				}
				else
				{
					NavView.SelectedItem = e.SourcePageType == typeof(MasterDetailPage) ? ItemsItem : HomeItem;
				}
			}
			finally
			{
				_syncing = false;
			}
			NavView.Header = (e.Content as IShellPageInfo)?.Title;
			SystemNavigationManager.GetForCurrentView().AppViewBackButtonVisibility = NavFrame.CanGoBack
				? AppViewBackButtonVisibility.Visible
				: AppViewBackButtonVisibility.Collapsed;
		}

		void OnBackRequested(object sender, BackRequestedEventArgs e)
		{
			if (!e.Handled && NavFrame.CanGoBack)
			{
				e.Handled = true;
				NavFrame.GoBack();
			}
		}
	}
}
