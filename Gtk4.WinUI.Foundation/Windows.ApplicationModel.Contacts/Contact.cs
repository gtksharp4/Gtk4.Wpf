using System;
using System.Text;
using Windows.Storage.Streams;

namespace Windows.ApplicationModel.Contacts;

/// <summary>
/// A person in an address book, reduced to the name, notes and pictures: the lists of addresses, e-mail addresses,
/// phone numbers, dates, jobs and accounts, and the aggregate and provider members, are not provided. The contact
/// is a plain object (there is no contact store). <see cref="FullName"/> is the honorific prefix, first, middle and
/// last names and honorific suffix joined by spaces, and <see cref="DisplayName"/> is
/// <see cref="DisplayNameOverride"/> if set, else the full name, else <see cref="Name"/>; the sort name is the last
/// name, then the first name.
/// </summary>
public sealed class Contact
{
	string _firstName = string.Empty;
	string _middleName = string.Empty;
	string _lastName = string.Empty;
	string _prefix = string.Empty;
	string _suffix = string.Empty;

	public Contact()
	{
	}

	public string DisplayName
	{
		get
		{
			if (DisplayNameOverride.Length > 0)
				return DisplayNameOverride;
			var full = FullName;
			return full.Length > 0 ? full : Name;
		}
	}

	public string DisplayNameOverride { get; set; } = string.Empty;

	public string FirstName
	{
		get => _firstName;
		set => _firstName = value ?? string.Empty;
	}

	public string FullName
	{
		get
		{
			var text = new StringBuilder();
			foreach (var part in new[] { _prefix, _firstName, _middleName, _lastName, _suffix })
			{
				if (part.Length == 0)
					continue;
				if (text.Length > 0)
					text.Append(' ');
				text.Append(part);
			}
			return text.ToString();
		}
	}

	public string HonorificNamePrefix
	{
		get => _prefix;
		set => _prefix = value ?? string.Empty;
	}

	public string HonorificNameSuffix
	{
		get => _suffix;
		set => _suffix = value ?? string.Empty;
	}

	public string Id { get; set; } = string.Empty;

	public bool IsMe => false;

	public string LastName
	{
		get => _lastName;
		set => _lastName = value ?? string.Empty;
	}

	public string MiddleName
	{
		get => _middleName;
		set => _middleName = value ?? string.Empty;
	}

	public string Name { get; set; } = string.Empty;

	public string Nickname { get; set; } = string.Empty;

	public string Notes { get; set; } = string.Empty;

	public string SortName
	{
		get
		{
			if (_lastName.Length == 0)
				return _firstName.Length > 0 ? _firstName : DisplayName;
			return _firstName.Length == 0 ? _lastName : _lastName + " " + _firstName;
		}
	}

	/// <summary>The picture the app sets; the contact has no store to derive the small and large pictures from.</summary>
	public IRandomAccessStreamReference SourceDisplayPicture { get; set; } = null!;

	public IRandomAccessStreamReference Thumbnail { get; set; } = null!;
}
