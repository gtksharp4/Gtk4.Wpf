namespace System.Windows.Controls;

public partial class PasswordBox
{
	/// <summary>Selects all the characters of the entry (the WinUI PasswordBox.SelectAll).</summary>
	internal void SelectAllCharacters() => _entry?.SelectRegion(0, -1);
}
