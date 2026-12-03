using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Gtk4.WinUI.Tests;

/// <summary>A CommunityToolkit.Mvvm-style observable object (SetProperty plus a generated-looking property).</summary>
public abstract class ObservableObjectLike : INotifyPropertyChanged
{
	public event PropertyChangedEventHandler? PropertyChanged;

	protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
	{
		if (System.Collections.Generic.EqualityComparer<T>.Default.Equals(field, value))
			return false;
		field = value;
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
		return true;
	}
}

public sealed class MainViewModel : ObservableObjectLike
{
	string _title = "Hello";
	int _count;

	public string Title
	{
		get => _title;
		set => SetProperty(ref _title, value);
	}

	public int Count
	{
		get => _count;
		private set => SetProperty(ref _count, value);
	}

	FriendViewModel? _friend;

	public FriendViewModel? Friend
	{
		get => _friend;
		set => SetProperty(ref _friend, value);
	}

	public bool IsEven => _count % 2 == 0;

	public int Increments { get; private set; }

	public void Increment()
	{
		Count++;
		Increments++;
	}

	public string Describe(int n, string suffix) => n + suffix;
}

public sealed class FriendViewModel : ObservableObjectLike
{
	string _name = "Fay";

	public string Name
	{
		get => _name;
		set => SetProperty(ref _name, value);
	}
}
