using System.Collections;
using System.ComponentModel;
using System.Reflection;
using Windows.UI.Xaml.Controls;

namespace Gtk4.Uwp.Tests.Xaml;

public sealed class DeferredViewModel : INotifyPropertyChanged
{
	bool _show;
	string _caption = "one";

	public event PropertyChangedEventHandler? PropertyChanged;

	public bool Show
	{
		get => _show;
		set { _show = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Show))); }
	}

	public string Caption
	{
		get => _caption;
		set { _caption = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Caption))); }
	}
}

public sealed partial class DeferredPage : Page
{
	public DeferredViewModel Vm { get; } = new DeferredViewModel();

	public DeferredPage()
	{
		InitializeComponent();
	}

	/// <summary>The number of entries the compiled binding engine of the page holds.</summary>
	public int EntryCount =>
		((IList)typeof(DeferredPage).GetNestedType("__GFBindings", BindingFlags.NonPublic)!
			.GetField("_entries", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(Bindings)!).Count;

	public bool InnerAssigned => Inner != null;

	public bool NestedAssigned => Nested != null;

	public bool PanelAssigned => Panel != null;
}
