using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using Microsoft.Windows.AppNotifications;

namespace Gtk4.WinUI.Platform;

/// <summary>
/// Shows app notifications through <c>GNotification</c> on a registered <c>GApplication</c>. GLib delivers these to
/// the desktop's notification service on Linux (freedesktop) and macOS; the Windows build has no such service, so
/// <see cref="CreateDefault"/> answers null there and the manager reports <c>Unsupported</c>. Only the title and body
/// (the first two non-attribution texts of the toast) and the priority are shown: buttons, inputs, images and progress
/// need GAction plumbing this layer does not set up, and a click does not raise <c>NotificationInvoked</c>.
/// This backend is not exercised by the tests, which use a fake; it has not been run on Linux or macOS.
/// </summary>
sealed class GLibNotificationBackend : IAppNotificationBackend
{
	readonly GLib.Application _application;

	GLibNotificationBackend(GLib.Application application)
	{
		_application = application;
	}

	public AppNotificationSetting Setting => AppNotificationSetting.Enabled;

	/// <summary>The backend of this system, or null where GNotification reaches no desktop or cannot be set up.</summary>
	internal static IAppNotificationBackend? CreateDefault()
	{
		if (OperatingSystem.IsWindows())
			return null;
		try
		{
			string id = ApplicationId();
			if (!GLib.Application.IdIsValid(id))
				return null;
			var application = new GLib.Application(id, GLib.ApplicationFlags.None);
			return application.Register(null!) ? new GLibNotificationBackend(application) : null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	public void Attach(Action<string, IDictionary<string, string>> invoked)
	{
	}

	public void Register(string displayName, Uri? iconUri)
	{
	}

	public void Unregister()
	{
	}

	public void Show(AppNotification notification)
	{
		var (title, body) = Texts(notification.Payload);
		var toast = new GLib.Notification(title)
		{
			Body = body,
			Priority = notification.Priority == AppNotificationPriority.High
				? GLib.NotificationPriority.High : GLib.NotificationPriority.Normal,
		};
		_application.SendNotification(IdOf(notification), toast);
	}

	/// <summary>A progress update is not shown: GNotification cannot change a notification in place.</summary>
	public void Update(AppNotification notification)
	{
	}

	public void Withdraw(AppNotification notification) => _application.WithdrawNotification(IdOf(notification));

	static string IdOf(AppNotification notification) => "gtk4winui-" + notification.Id;

	/// <summary>The title and the body of a toast payload: its first two texts that are not the attribution line.</summary>
	internal static (string Title, string Body) Texts(string payload)
	{
		try
		{
			var texts = XElement.Parse(payload).Descendants("text")
				.Where(t => (string?)t.Attribute("placement") != "attribution").Select(t => t.Value).ToList();
			return (texts.Count > 0 ? texts[0] : string.Empty, texts.Count > 1 ? texts[1] : string.Empty);
		}
		catch (System.Xml.XmlException)
		{
			return (string.Empty, string.Empty);
		}
	}

	static string ApplicationId()
	{
		string name = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? "app";
		var id = new StringBuilder("org.gtk4winui.");
		foreach (char c in name)
			id.Append(char.IsLetterOrDigit(c) && c < 128 ? c : '_');
		return id.ToString();
	}
}
