using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace ShellApp.Views
{
	public sealed partial class HomePage : Page, IShellPageInfo
	{
		public HomePage()
		{
			InitializeComponent();
		}

		public string Title => "Home";

		protected override void OnNavigatedTo(NavigationEventArgs e)
		{
			ItemCountText.Text = SampleItem.CreateAll().Count + " items available";
		}
	}
}
