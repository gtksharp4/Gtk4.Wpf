namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Implemented by a data source that identifies its items by a stable key. The <see cref="ItemsSourceView"/> of an
/// <see cref="ItemsRepeater"/> whose ItemsSource implements it exposes the mapping.
/// </summary>
public interface IKeyIndexMapping
{
	string KeyFromIndex(int index);

	int IndexFromKey(string key);
}
