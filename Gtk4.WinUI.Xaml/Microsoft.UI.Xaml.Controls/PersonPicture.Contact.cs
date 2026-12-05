using Windows.ApplicationModel.Contacts;

namespace Microsoft.UI.Xaml.Controls;

public partial class PersonPicture
{
	public static DependencyProperty ContactProperty { get; } = DependencyProperty.Register(
		nameof(Contact), typeof(Contact), typeof(PersonPicture), new PropertyMetadata(null!));

	/// <summary>
	/// The contact to show. Its name gives the initials: the first letters of the first and the last name, else those
	/// of its display name. A contact takes precedence over <see cref="Initials"/> and <see cref="DisplayName"/>.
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
		if (Contact is { } contact)
		{
			string first = Letter(contact.FirstName), last = Letter(contact.LastName);
			if (first.Length + last.Length > 0)
				return (first + last).ToUpperInvariant();
			return InitialsOf(contact.DisplayName);
		}
		return Initials.Length > 0 ? Initials : InitialsOf(DisplayName);
	}

	static string Letter(string name)
	{
		foreach (char c in name)
			if (char.IsLetterOrDigit(c))
				return c.ToString();
		return string.Empty;
	}
}
