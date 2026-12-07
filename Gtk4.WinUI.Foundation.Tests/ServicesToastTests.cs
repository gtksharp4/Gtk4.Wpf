using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Microsoft.Windows.AppNotifications;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>The UWP toast, tile and badge types over a fake notification backend.</summary>
public sealed class ServicesToastTests : IDisposable
{
	sealed class FakeBackend : IAppNotificationBackend
	{
		Action<string, IDictionary<string, string>>? _invoked;

		public AppNotificationSetting Setting => AppNotificationSetting.Enabled;

		public List<AppNotification> Shown { get; } = new List<AppNotification>();

		public void Attach(Action<string, IDictionary<string, string>> invoked) => _invoked = invoked;

		public void Register(string displayName, Uri? iconUri)
		{
		}

		public void Unregister()
		{
		}

		public void Show(AppNotification notification) => Shown.Add(notification);

		public void Update(AppNotification notification)
		{
		}

		public void Withdraw(AppNotification notification) => Shown.Remove(notification);

		public void Click(string argument) => _invoked!(argument, new Dictionary<string, string>());
	}

	readonly FakeBackend _backend = new FakeBackend();

	public ServicesToastTests()
	{
		AppNotificationManager.Backend = _backend;
		ToastNotificationManager.History.Clear();
	}

	public void Dispose()
	{
		ToastNotificationManager.History.Clear();
		AppNotificationManager.Reset();
	}

	static XmlDocument TextToast(string title, string body = "")
	{
		var doc = ToastNotificationManager.GetTemplateContent(ToastTemplateType.ToastText02);
		var texts = doc.GetElementsByTagName("text");
		texts.Item(0).AppendChild(doc.CreateTextNode(title));
		texts.Item(1).AppendChild(doc.CreateTextNode(body));
		return doc;
	}

	[Theory]
	[InlineData(ToastTemplateType.ToastText01, 1, 0)]
	[InlineData(ToastTemplateType.ToastText02, 2, 0)]
	[InlineData(ToastTemplateType.ToastText04, 3, 0)]
	[InlineData(ToastTemplateType.ToastImageAndText02, 2, 1)]
	public void A_template_has_its_text_and_image_slots(ToastTemplateType type, int texts, int images)
	{
		var doc = ToastNotificationManager.GetTemplateContent(type);
		Assert.Equal(texts, doc.GetElementsByTagName("text").Count);
		Assert.Equal(images, doc.GetElementsByTagName("image").Count);
		Assert.Equal(type.ToString(), ((XmlElement)doc.GetElementsByTagName("binding").Item(0)).GetAttribute("template"));
	}

	[Fact]
	public void A_shown_toast_reaches_the_backend_with_its_content_and_settings()
	{
		var toast = new ToastNotification(TextToast("Title", "Body")) { Tag = "t", Group = "g", SuppressPopup = false };
		ToastNotificationManager.CreateToastNotifier().Show(toast);
		var shown = Assert.Single(_backend.Shown);
		Assert.Equal("t", shown.Tag);
		Assert.Equal("g", shown.Group);
		Assert.Equal(new[] { "Title", "Body" }, XElement.Parse(shown.Payload).Descendants("text").Select(e => e.Value));
		Assert.Single(ToastNotificationManager.History.GetHistory());
		Assert.Equal(NotificationSetting.Enabled, ToastNotificationManager.CreateToastNotifier().Setting);
	}

	[Fact]
	public void Showing_a_toast_with_the_same_tag_replaces_it_and_history_removes_by_tag()
	{
		var notifier = ToastNotificationManager.CreateToastNotifier("app");
		notifier.Show(new ToastNotification(TextToast("one")) { Tag = "t" });
		notifier.Show(new ToastNotification(TextToast("two")) { Tag = "t" });
		Assert.Single(_backend.Shown);
		notifier.Show(new ToastNotification(TextToast("three")) { Tag = "u", Group = "g" });
		ToastNotificationManager.History.Remove("u", "g");
		Assert.Single(_backend.Shown);
		ToastNotificationManager.History.Clear();
		Assert.Empty(_backend.Shown);
		Assert.Empty(ToastNotificationManager.History.GetHistory());
	}

	[Fact]
	public void Hide_withdraws_the_toast_and_raises_Dismissed()
	{
		var toast = new ToastNotification(TextToast("x"));
		ToastDismissalReason? reason = null;
		toast.Dismissed += (s, e) => reason = e.Reason;
		var notifier = ToastNotificationManager.CreateToastNotifier();
		notifier.Show(toast);
		notifier.Hide(toast);
		Assert.Empty(_backend.Shown);
		Assert.Equal(ToastDismissalReason.ApplicationHidden, reason);
	}

	[Fact]
	public void A_click_raises_Activated_on_the_toast_with_that_launch_argument()
	{
		var first = new ToastNotification(TextToast("a"));
		first.Content.DocumentElement.SetAttribute("launch", "open=1");
		var second = new ToastNotification(TextToast("b"));
		second.Content.DocumentElement.SetAttribute("launch", "open=2");
		string? got1 = null, got2 = null;
		first.Activated += (s, e) => got1 = ((ToastActivatedEventArgs)e).Arguments;
		second.Activated += (s, e) => got2 = ((ToastActivatedEventArgs)e).Arguments;
		var notifier = ToastNotificationManager.CreateToastNotifier();
		notifier.Show(first);
		notifier.Show(second);
		_backend.Click("open=1");
		Assert.Equal("open=1", got1);
		Assert.Null(got2);
	}

	[Fact]
	public void Without_a_backend_the_notifier_reports_it_disabled_and_shows_nothing()
	{
		AppNotificationManager.Backend = null;
		var notifier = ToastNotificationManager.CreateToastNotifier();
		Assert.Equal(NotificationSetting.DisabledForApplication, notifier.Setting);
		notifier.Show(new ToastNotification(TextToast("x")));
		Assert.Empty(_backend.Shown);
		Assert.Equal(NotificationUpdateResult.Failed, notifier.Update(new NotificationData(), "t"));
	}

	[Fact]
	public void Scheduled_toasts_are_listed_removed_and_delivered()
	{
		var notifier = ToastNotificationManager.CreateToastNotifier();
		var later = new ScheduledToastNotification(TextToast("later"), DateTimeOffset.Now.AddHours(1));
		notifier.AddToSchedule(later);
		Assert.Same(later, Assert.Single(notifier.GetScheduledToastNotifications()));
		notifier.RemoveFromSchedule(later);
		Assert.Empty(notifier.GetScheduledToastNotifications());
		var soon = new ScheduledToastNotification(TextToast("soon"), DateTimeOffset.Now.AddMilliseconds(100)) { Tag = "s" };
		notifier.AddToSchedule(soon);
		System.Threading.SpinWait.SpinUntil(() => _backend.Shown.Count == 1, TimeSpan.FromSeconds(10));
		Assert.Equal("s", Assert.Single(_backend.Shown).Tag);
		Assert.Empty(notifier.GetScheduledToastNotifications());
		Assert.Throws<ArgumentException>(
			() => notifier.AddToSchedule(new ScheduledToastNotification(TextToast("p"), DateTimeOffset.Now.AddMinutes(-1))));
	}


	[Fact]
	public void The_schedule_is_shared_by_all_notifiers_of_the_app()
	{
		var toast = new ScheduledToastNotification(TextToast("shared"), DateTimeOffset.Now.AddHours(1));
		ToastNotificationManager.CreateToastNotifier().AddToSchedule(toast);
		var other = ToastNotificationManager.CreateToastNotifier();
		Assert.Same(toast, Assert.Single(other.GetScheduledToastNotifications()));
		other.RemoveFromSchedule(toast);
		Assert.Empty(ToastNotificationManager.CreateToastNotifier().GetScheduledToastNotifications());
	}

	[Fact]
	public void A_toast_due_almost_immediately_is_still_delivered()
	{
		var notifier = ToastNotificationManager.CreateToastNotifier();
		notifier.AddToSchedule(new ScheduledToastNotification(TextToast("now"), DateTimeOffset.Now.AddMilliseconds(60)));
		System.Threading.SpinWait.SpinUntil(() => _backend.Shown.Count == 1, TimeSpan.FromSeconds(10));
		Assert.Single(_backend.Shown);
	}
	[Fact]
	public void Tiles_and_badges_are_accepted_and_dropped()
	{
		var updater = TileUpdateManager.CreateTileUpdaterForApplication();
		var tile = TileUpdateManager.GetTemplateContent(TileTemplateType.TileWide310x150Text03);
		tile.GetElementsByTagName("text").Item(0).AppendChild(tile.CreateTextNode("hi"));
		updater.Update(new TileNotification(tile));
		updater.Clear();
		Assert.True(TileUpdateManager.GetTemplateContent(TileTemplateType.TileWideImageCollection)
			.GetElementsByTagName("image").Count >= 1);
		var badge = BadgeUpdateManager.GetTemplateContent(BadgeTemplateType.BadgeNumber);
		((XmlElement)badge.GetElementsByTagName("badge").Item(0)).SetAttribute("value", "3");
		BadgeUpdateManager.CreateBadgeUpdaterForApplication().Update(new BadgeNotification(badge));
		Assert.Throws<ArgumentNullException>(() => updater.Update(null!));
		Assert.Empty(_backend.Shown);
	}
}
