using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
using Microsoft.Windows.BadgeNotifications;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>App notifications and badges against a fake backend, and the payload the builder writes.</summary>
public sealed class NotificationTests : IDisposable
{
	sealed class FakeBackend : IAppNotificationBackend
	{
		Action<string, IDictionary<string, string>>? _invoked;

		public AppNotificationSetting Setting { get; set; } = AppNotificationSetting.Enabled;

		public List<string> Log { get; } = new List<string>();

		public List<AppNotification> Shown { get; } = new List<AppNotification>();

		public void Attach(Action<string, IDictionary<string, string>> invoked) => _invoked = invoked;

		public void Register(string displayName, Uri? iconUri) => Log.Add("register:" + displayName);

		public void Unregister() => Log.Add("unregister");

		public void Show(AppNotification notification)
		{
			Shown.Add(notification);
			Log.Add("show:" + notification.Id);
		}

		public void Update(AppNotification notification) => Log.Add("update:" + notification.Id);

		public void Withdraw(AppNotification notification)
		{
			Shown.Remove(notification);
			Log.Add("withdraw:" + notification.Id);
		}

		public void Click(string argument, IDictionary<string, string>? input = null) =>
			_invoked!(argument, input ?? new Dictionary<string, string>());
	}

	readonly FakeBackend _backend = new FakeBackend();

	public NotificationTests()
	{
		AppNotificationManager.Backend = _backend;
	}

	public void Dispose()
	{
		AppNotificationManager.Reset();
		BadgeNotificationManager.Backend = null;
		BadgeNotificationManager.Current.ClearBadge();
	}

	static XElement Toast(AppNotification n) => XElement.Parse(n.Payload);

	[Fact]
	public void Without_a_backend_nothing_is_supported_and_nothing_is_shown()
	{
		AppNotificationManager.Backend = null;
		var manager = AppNotificationManager.Default;
		Assert.False(AppNotificationManager.IsSupported());
		Assert.Equal(AppNotificationSetting.Unsupported, manager.Setting);
		manager.Register();
		manager.Show(new AppNotification("<toast/>"));
		Assert.Empty(manager.GetAllAsync().AsTask().Result);
		var result = manager.UpdateAsync(new AppNotificationProgressData(1), "t").AsTask().Result;
		Assert.Equal(AppNotificationProgressResult.Unsupported, result);
	}

	[Fact]
	public async Task Show_gives_each_notification_an_id_and_a_tag_replaces_the_earlier_one()
	{
		var manager = AppNotificationManager.Default;
		Assert.True(AppNotificationManager.IsSupported());
		var first = new AppNotification("<toast/>") { Tag = "t", Group = "g" };
		var second = new AppNotification("<toast/>") { Tag = "t", Group = "g" };
		var other = new AppNotification("<toast/>") { Tag = "other" };
		manager.Show(first);
		manager.Show(second);
		manager.Show(other);
		Assert.True(first.Id > 0 && second.Id > first.Id && other.Id > second.Id);
		var all = await manager.GetAllAsync();
		Assert.Equal(new[] { second, other }, all);
		Assert.Contains("withdraw:" + first.Id, _backend.Log);
	}

	[Fact]
	public async Task The_remove_methods_withdraw_what_matches()
	{
		var manager = AppNotificationManager.Default;
		var a = new AppNotification("<toast/>") { Tag = "a", Group = "x" };
		var b = new AppNotification("<toast/>") { Tag = "b", Group = "x" };
		var c = new AppNotification("<toast/>") { Tag = "c", Group = "y" };
		var d = new AppNotification("<toast/>");
		foreach (var n in new[] { a, b, c, d })
			manager.Show(n);
		await manager.RemoveByTagAsync("a");
		Assert.DoesNotContain(a, await manager.GetAllAsync());
		await manager.RemoveByGroupAsync("x");
		Assert.DoesNotContain(b, await manager.GetAllAsync());
		await manager.RemoveByTagAndGroupAsync("c", "y");
		Assert.Equal(new[] { d }, await manager.GetAllAsync());
		await manager.RemoveByIdAsync(d.Id);
		Assert.Empty(await manager.GetAllAsync());
		manager.Show(a);
		await manager.RemoveAllAsync();
		Assert.Empty(await manager.GetAllAsync());
		Assert.Empty(_backend.Shown);
	}

	[Fact]
	public async Task UpdateAsync_changes_the_progress_of_the_notification_with_the_tag()
	{
		var manager = AppNotificationManager.Default;
		var n = new AppNotification("<toast/>") { Tag = "dl", Progress = new AppNotificationProgressData(1) { Value = 0.1 } };
		manager.Show(n);
		var ok = await manager.UpdateAsync(new AppNotificationProgressData(2) { Value = 0.5, Status = "Half" }, "dl");
		Assert.Equal(AppNotificationProgressResult.Succeeded, ok);
		Assert.Equal(0.5, n.Progress!.Value);
		var stale = await manager.UpdateAsync(new AppNotificationProgressData(1) { Value = 0.9 }, "dl");
		Assert.Equal(AppNotificationProgressResult.Succeeded, stale);
		Assert.Equal(0.5, n.Progress.Value);
		var missing = await manager.UpdateAsync(new AppNotificationProgressData(3), "none");
		Assert.Equal(AppNotificationProgressResult.AppNotificationNotFound, missing);
		Assert.Contains("update:" + n.Id, _backend.Log);
	}

	[Fact]
	public void A_click_raises_NotificationInvoked_with_the_decoded_arguments()
	{
		var manager = AppNotificationManager.Default;
		manager.Register("My app", null!);
		AppNotificationActivatedEventArgs? seen = null;
		manager.NotificationInvoked += (sender, args) => seen = args;
		_backend.Click("action=reply;id=5%3B6", new Dictionary<string, string> { ["text"] = "hi" });
		Assert.NotNull(seen);
		Assert.Equal("action=reply;id=5%3B6", seen!.Argument);
		Assert.Equal("reply", seen.Arguments["action"]);
		Assert.Equal("5;6", seen.Arguments["id"]);
		Assert.Equal("hi", seen.UserInput["text"]);
		Assert.Contains("register:My app", _backend.Log);
	}

	[Fact]
	public void The_builder_writes_the_toast_xml()
	{
		var notification = new AppNotificationBuilder()
			.AddArgument("action", "open")
			.AddArgument("path", "a;b=c")
			.SetScenario(AppNotificationScenario.Reminder)
			.SetDuration(AppNotificationDuration.Long)
			.SetTimeStamp(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero))
			.AddText("Title")
			.AddText("Body", new AppNotificationTextProperties().SetMaxLines(2).SetLanguage("en-US"))
			.SetAttributionText("via Gtk4")
			.SetAppLogoOverride(new Uri("file:///logo.png"), AppNotificationImageCrop.Circle, "logo")
			.SetHeroImage(new Uri("file:///hero.png"))
			.SetInlineImage(new Uri("file:///inline.png"))
			.AddTextBox("reply", "Type here", "Reply")
			.AddComboBox(new AppNotificationComboBox("pick").SetTitle("Pick").AddItem("1", "One").AddItem("2", "Two")
				.SetSelectedItem("2"))
			.AddButton(new AppNotificationButton("Send").AddArgument("action", "send").SetInputId("reply")
				.SetButtonStyle(AppNotificationButtonStyle.Success).SetToolTip("Send it"))
			.AddButton(new AppNotificationButton("Docs").SetInvokeUri(new Uri("https://example.com/")))
			.AddProgressBar(new AppNotificationProgressBar().SetTitle("Copy").SetValue(0.25).BindStatus())
			.SetAudioEvent(AppNotificationSoundEvent.Alarm2, AppNotificationAudioLooping.Loop)
			.SetTag("tag").SetGroup("group")
			.BuildNotification();

		Assert.Equal("tag", notification.Tag);
		Assert.Equal("group", notification.Group);
		var toast = Toast(notification);
		Assert.Equal("action=open;path=a%3Bb%3Dc", (string)toast.Attribute("launch")!);
		Assert.Equal("reminder", (string)toast.Attribute("scenario")!);
		Assert.Equal("long", (string)toast.Attribute("duration")!);
		Assert.Equal("2026-01-02T03:04:05Z", (string)toast.Attribute("displayTimestamp")!);
		var binding = toast.Element("visual")!.Element("binding")!;
		Assert.Equal("ToastGeneric", (string)binding.Attribute("template")!);
		var texts = binding.Elements("text").ToList();
		Assert.Equal("Title", texts[0].Value);
		Assert.Equal("2", (string)texts[1].Attribute("hint-maxLines")!);
		Assert.Equal("en-US", (string)texts[1].Attribute("lang")!);
		Assert.Equal("attribution", (string)texts[2].Attribute("placement")!);
		var images = binding.Elements("image").ToList();
		Assert.Equal(new[] { "appLogoOverride", "hero", null }, images.Select(i => (string?)i.Attribute("placement")));
		Assert.Equal("circle", (string)images[0].Attribute("hint-crop")!);
		var progress = binding.Element("progress")!;
		Assert.Equal("{progressStatus}", (string)progress.Attribute("status")!);
		Assert.Equal("0.25", (string)progress.Attribute("value")!);
		var actions = toast.Element("actions")!;
		Assert.Equal("text", (string)actions.Elements("input").First().Attribute("type")!);
		var combo = actions.Elements("input").Last();
		Assert.Equal("selection", (string)combo.Attribute("type")!);
		Assert.Equal("2", (string)combo.Attribute("defaultInput")!);
		Assert.Equal(2, combo.Elements("selection").Count());
		var send = actions.Elements("action").First();
		Assert.Equal("action=send", (string)send.Attribute("arguments")!);
		Assert.Equal("reply", (string)send.Attribute("hint-inputId")!);
		Assert.Equal("Success", (string)send.Attribute("hint-buttonStyle")!);
		var docs = actions.Elements("action").Last();
		Assert.Equal("protocol", (string)docs.Attribute("activationType")!);
		Assert.Equal("https://example.com/", (string)docs.Attribute("arguments")!);
		var audio = toast.Element("audio")!;
		Assert.Equal("ms-winsoundevent:Notification.Looping.Alarm2", (string)audio.Attribute("src")!);
		Assert.Equal("true", (string)audio.Attribute("loop")!);
	}

	[Fact]
	public void MuteAudio_and_an_empty_builder_write_a_minimal_toast()
	{
		var empty = Toast(new AppNotificationBuilder().BuildNotification());
		Assert.Null(empty.Attribute("launch"));
		Assert.Null(empty.Element("actions"));
		var muted = Toast(new AppNotificationBuilder().AddText("x").MuteAudio().BuildNotification());
		Assert.Equal("true", (string)muted.Element("audio")!.Attribute("silent")!);
		Assert.Equal("ms-winsoundevent:Notification.Default", (string)Toast(new AppNotificationBuilder()
			.SetAudioEvent(AppNotificationSoundEvent.Default).BuildNotification()).Element("audio")!.Attribute("src")!);
	}

	sealed class FakeBadge : IBadgeBackend
	{
		public List<string> Calls { get; } = new List<string>();

		public void SetCount(uint count) => Calls.Add("count:" + count);

		public void SetGlyph(BadgeNotificationGlyph glyph) => Calls.Add("glyph:" + glyph);

		public void Clear() => Calls.Add("clear");
	}

	[Fact]
	public void Badges_record_the_last_value_and_reach_the_backend()
	{
		var fake = new FakeBadge();
		BadgeNotificationManager.Backend = fake;
		var badge = BadgeNotificationManager.Current;
		badge.SetBadgeAsCount(5);
		Assert.Equal(5u, badge.Count);
		badge.SetBadgeAsGlyph(BadgeNotificationGlyph.Alert);
		Assert.Equal(BadgeNotificationGlyph.Alert, badge.Glyph);
		Assert.Equal(0u, badge.Count);
		badge.SetBadgeAsCount(0);
		Assert.Equal(BadgeNotificationGlyph.None, badge.Glyph);
		badge.SetBadgeAsGlyph(BadgeNotificationGlyph.None);
		Assert.Equal(new[] { "count:5", "glyph:Alert", "clear", "clear" }, fake.Calls);
		Assert.Throws<ArgumentOutOfRangeException>(() => badge.SetBadgeAsGlyph((BadgeNotificationGlyph)99));
	}
}
