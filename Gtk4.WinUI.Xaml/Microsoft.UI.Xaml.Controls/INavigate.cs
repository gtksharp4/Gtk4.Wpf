using System;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>An object that navigates to a page of a given type, implemented by <see cref="Frame"/>.</summary>
public interface INavigate
{
	bool Navigate(Type sourcePageType);
}

public partial class Frame : INavigate
{
}
