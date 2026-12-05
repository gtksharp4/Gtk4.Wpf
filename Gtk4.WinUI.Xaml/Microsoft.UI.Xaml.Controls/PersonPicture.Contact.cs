using Windows.ApplicationModel.Contacts;

namespace Microsoft.UI.Xaml.Controls;

public partial class PersonPicture
{
	public static DependencyProperty ContactProperty { get; } = DependencyProperty.Register(
		nameof(Contact), typeof(Contact), typeof(PersonPicture), new PropertyMetadata(null!));

	/// <summary>
	/// The contact to show. When neither <see cref="Initials"/> nor <see cref="DisplayName"/> gives initials, its name
	/// does: the first letters of the first and the last name, else those of its display name.
	/// The contact's pictures are not shown (they are streams to decode; use <see cref="ProfilePicture"/>), and
	/// <see cref="DisplayName"/> is not changed by it.
	/// </summary>
	public Contact Contact
	{
		get => (Contact)GetValue(ContactProperty);
		set => SetValue(ContactProperty, value);
	}

	string ResolveInitials()
	{
		if (Initials.Length > 0)
			return Initials;
		var fromName = InitialsOf(DisplayName);
		if (fromName.Length > 0 || Contact is not { } contact)
			return fromName;
		string first = Letter(contact.FirstName), last = Letter(contact.LastName);
		if (first.Length + last.Length > 0)
			return (first + last).ToUpperInvariant();
		return InitialsOf(contact.DisplayName);
	}

	static string Letter(string name)
	{
		foreach (char c in name)
			if (char.IsLetterOrDigit(c))
				return c.ToString();
		return string.Empty;
	}
}
