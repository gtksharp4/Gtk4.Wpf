using System;
using System.Linq;
using Microsoft.Windows.Storage;
using Windows.System;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary><c>Windows.System.User</c> (the account the process runs as) and <c>ApplicationData.GetForUser</c>.</summary>
public sealed class SystemUserTests
{
	[Fact]
	public void The_default_user_is_the_one_local_authenticated_account()
	{
		var user = User.GetDefault();
		Assert.Equal(UserType.LocalUser, user.Type);
		Assert.Equal(UserAuthenticationStatus.LocallyAuthenticated, user.AuthenticationStatus);
		Assert.Contains(Environment.UserName, user.NonRoamableId, StringComparison.OrdinalIgnoreCase);
		Assert.Same(user, User.GetFromId(user.NonRoamableId));
		Assert.Equal(user, User.GetFromId(user.NonRoamableId.ToUpperInvariant()));
		Assert.Throws<ArgumentException>(() => User.GetFromId("nobody-" + Guid.NewGuid()));
		Assert.Throws<ArgumentNullException>(() => User.GetFromId(null!));
	}

	[Fact]
	public void FindAllAsync_lists_the_user_when_the_filters_match()
	{
		var all = User.FindAllAsync().AsTask().GetAwaiter().GetResult();
		Assert.Single(all);
		Assert.Equal(User.GetDefault(), all[0]);
		Assert.Single(User.FindAllAsync(UserType.LocalUser).AsTask().GetAwaiter().GetResult());
		Assert.Single(User.FindAllAsync(UserType.LocalUser, UserAuthenticationStatus.LocallyAuthenticated)
			.AsTask().GetAwaiter().GetResult());
		Assert.Empty(User.FindAllAsync(UserType.RemoteGuest).AsTask().GetAwaiter().GetResult());
		Assert.Empty(User.FindAllAsync(UserType.LocalUser, UserAuthenticationStatus.Unauthenticated)
			.AsTask().GetAwaiter().GetResult());
	}

	[Fact]
	public void ApplicationData_GetForUser_gives_the_default_data_of_the_current_user()
	{
		using var forUser = ApplicationData.GetForUser(User.GetDefault());
		using var standard = ApplicationData.GetDefault();
		Assert.Equal(standard.LocalPath, forUser.LocalPath);
		Assert.Equal(standard.TemporaryPath, forUser.TemporaryPath);
		Assert.Throws<ArgumentNullException>(() => ApplicationData.GetForUser(null!));
		Assert.Equal(1, User.FindAllAsync().AsTask().GetAwaiter().GetResult().Count(u => u.Equals(User.GetDefault())));
	}
}
