using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using global::Windows.Foundation;

namespace Windows.System;

/// <summary>The kind of a user account.</summary>
public enum UserType
{
	LocalUser = 0,
	RemoteUser = 1,
	LocalGuest = 2,
	RemoteGuest = 3,
	SystemManaged = 4,
}

/// <summary>How a user was signed in.</summary>
public enum UserAuthenticationStatus
{
	Unauthenticated = 0,
	LocallyAuthenticated = 1,
	RemotelyAuthenticated = 2,
}

/// <summary>
/// A user of the machine. The layer knows the account the process runs as, and only that one: it is a
/// <see cref="UserType.LocalUser"/>, <see cref="UserAuthenticationStatus.LocallyAuthenticated"/>, and the one
/// <see cref="GetDefault"/> and <see cref="FindAllAsync()"/> give. Its <see cref="NonRoamableId"/> is the account name
/// (<c>domain\user</c>), not an opaque identifier. <c>GetPropertyAsync</c>, <c>GetPropertiesAsync</c>, <c>GetPictureAsync</c>,
/// <c>CheckUserAgeConsentGroupAsync</c> and <c>CreateWatcher</c> are not provided: they read the Windows account
/// service. Users are equal when their ids are.
/// </summary>
public sealed class User : IEquatable<User>
{
	static readonly User Current = new User(Environment.UserDomainName + "\\" + Environment.UserName);

	User(string id)
	{
		NonRoamableId = id;
	}

	public string NonRoamableId { get; }

	public UserType Type => UserType.LocalUser;

	public UserAuthenticationStatus AuthenticationStatus => UserAuthenticationStatus.LocallyAuthenticated;

	public static User GetDefault() => Current;

	public static IAsyncOperation<IReadOnlyList<User>> FindAllAsync() => Find(null, null);

	public static IAsyncOperation<IReadOnlyList<User>> FindAllAsync(UserType type) => Find(type, null);

	public static IAsyncOperation<IReadOnlyList<User>> FindAllAsync(UserType type, UserAuthenticationStatus status) =>
		Find(type, status);

	/// <summary>The user with the given id; an id that is not the current account's is an <see cref="ArgumentException"/>.</summary>
	public static User GetFromId(string nonRoamableId)
	{
		if (nonRoamableId == null)
			throw new ArgumentNullException(nameof(nonRoamableId));
		if (!string.Equals(nonRoamableId, Current.NonRoamableId, StringComparison.OrdinalIgnoreCase))
			throw new ArgumentException("There is no user with this id on the machine.", nameof(nonRoamableId));
		return Current;
	}

	public bool Equals(User? other) =>
		other != null && string.Equals(NonRoamableId, other.NonRoamableId, StringComparison.OrdinalIgnoreCase);

	public override bool Equals(object? obj) => Equals(obj as User);

	public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(NonRoamableId);

	static IAsyncOperation<IReadOnlyList<User>> Find(UserType? type, UserAuthenticationStatus? status)
	{
		bool match = (type == null || type == Current.Type) && (status == null || status == Current.AuthenticationStatus);
		IReadOnlyList<User> users = match ? new[] { Current } : Array.Empty<User>();
		return Async.FromTask(Task.FromResult(users));
	}
}
