using System;
using Windows.ApplicationModel;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace ShellApp.Views
{
	public sealed partial class SettingsPage : Page, IShellPageInfo
	{
		bool _loading;

		public SettingsPage()
		{
			InitializeComponent();
		}

		public string Title => "Settings";

		protected override void OnNavigatedTo(NavigationEventArgs e)
		{
			_loading = true;
			switch (ThemeService.Current)
			{
				case ElementTheme.Light:
					LightRadio.IsChecked = true;
					break;
				case ElementTheme.Dark:
					DarkRadio.IsChecked = true;
					break;
				default:
					DefaultRadio.IsChecked = true;
					break;
			}
			_loading = false;

			var package = Package.Current;
			var version = package.Id.Version;
			AboutName.Text = package.DisplayName;
			AboutVersion.Text = string.Format("Version {0}.{1}.{2}.{3}", version.Major, version.Minor, version.Build, version.Revision);
			AboutPublisher.Text = package.PublisherDisplayName;
		}

		void OnThemeChecked(object sender, RoutedEventArgs e)
		{
			if (!_loading && Enum.TryParse((string)((RadioButton)sender).Tag, out ElementTheme theme))
			{
				ThemeService.Set(theme);
			}
		}
	}
}
