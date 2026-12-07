using System;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Storage;

namespace Windows.System.UserProfile;

public enum AccountPictureKind
{
	SmallImage = 0,
	LargeImage = 1,
	Video = 2,
}

/// <summary>
/// The account of the user as far as it is portable: the display name is the user name of the operating system, the
/// principal name is <c>user@domain</c> on a domain-joined machine and empty otherwise. First and last name, the
/// SIP address and the account picture are not available (empty, null), and the account picture cannot be set
/// (the <c>SetAccountPicture*</c> members are not provided).
/// </summary>
public static class UserInformation
{
	public static bool AccountPictureChangeEnabled => false;

	public static bool NameAccessAllowed => true;

#pragma warning disable CS0067
	public static event EventHandler<object>? AccountPictureChanged;
#pragma warning restore CS0067

	public static IStorageFile GetAccountPicture(AccountPictureKind kind) => null!;

	public static IAsyncOperation<string> GetDisplayNameAsync() => Task.FromResult(Environment.UserName).AsAsyncOperation();

	public static IAsyncOperation<string> GetFirstNameAsync() => Task.FromResult(string.Empty).AsAsyncOperation();

	public static IAsyncOperation<string> GetLastNameAsync() => Task.FromResult(string.Empty).AsAsyncOperation();

	public static IAsyncOperation<string> GetPrincipalNameAsync()
	{
		var domain = Domain();
		return Task.FromResult(domain.Length == 0 ? string.Empty : Environment.UserName + "@" + domain).AsAsyncOperation();
	}

	public static IAsyncOperation<Uri> GetSessionInitiationProtocolUriAsync() => Task.FromResult<Uri>(null!).AsAsyncOperation();

	public static IAsyncOperation<string> GetDomainNameAsync() => Task.FromResult(Domain()).AsAsyncOperation();

	static string Domain()
	{
		var domain = Environment.UserDomainName;
		return string.Equals(domain, Environment.MachineName, StringComparison.OrdinalIgnoreCase) ? string.Empty : domain;
	}
}
