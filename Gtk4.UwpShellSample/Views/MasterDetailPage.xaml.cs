using System.Linq;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace ShellApp.Views
{
	/// <summary>A bound list and the detail of its selection.</summary>
	public sealed partial class MasterDetailPage : Page, IShellPageInfo
	{
		public MasterDetailPage()
		{
			InitializeComponent();
			NavigationCacheMode = NavigationCacheMode.Required;
			ItemList.ItemsSource = SampleItem.CreateAll();
		}

		public string Title => "Items";

		/// <summary>The id of the selected item, 0 for none.</summary>
		public int SelectedItemId
		{
			get => (ItemList.SelectedItem as SampleItem)?.Id ?? 0;
			set => ItemList.SelectedItem = ((System.Collections.Generic.IEnumerable<SampleItem>)ItemList.ItemsSource)
				.FirstOrDefault(i => i.Id == value);
		}

		protected override void OnNavigatedTo(NavigationEventArgs e)
		{
			int pending = SessionState.SelectedItemId;
			if (pending != 0 && pending != SelectedItemId)
			{
				SelectedItemId = pending;
			}
		}

		void OnItemSelected(object sender, SelectionChangedEventArgs e)
		{
			DetailPane.DataContext = ItemList.SelectedItem;
			SessionState.SelectedItemId = SelectedItemId;
		}
	}
}
