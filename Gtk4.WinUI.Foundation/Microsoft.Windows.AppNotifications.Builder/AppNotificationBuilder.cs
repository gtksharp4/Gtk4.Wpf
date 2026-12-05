using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;

namespace Microsoft.Windows.AppNotifications.Builder;

/// <summary>Builds the toast XML of an <see cref="AppNotification"/>.</summary>
public sealed class AppNotificationBuilder
{
	readonly Dictionary<string, string> _arguments = new Dictionary<string, string>();
	readonly List<(string Text, AppNotificationTextProperties? Properties)> _texts =
		new List<(string, AppNotificationTextProperties?)>();
	readonly List<XElement> _images = new List<XElement>();
	readonly List<XElement> _inputs = new List<XElement>();
	readonly List<XElement> _actions = new List<XElement>();
	readonly List<AppNotificationProgressBar> _progress = new List<AppNotificationProgressBar>();
	AppNotificationDuration _duration;
	AppNotificationScenario _scenario;
	DateTimeOffset? _timestamp;
	string? _attribution;
	string? _attributionLanguage;
	XElement? _audio;
	string _tag = string.Empty;
	string _group = string.Empty;

	public AppNotificationBuilder()
	{
	}

	/// <summary>Urgent notifications are written to the payload; whether a backend honours them is its own matter.</summary>
	public static bool IsUrgentScenarioSupported() => true;

	public AppNotificationBuilder AddArgument(string key, string value)
	{
		_arguments[key] = value;
		return this;
	}

	public AppNotificationBuilder SetTimeStamp(DateTimeOffset value)
	{
		_timestamp = value;
		return this;
	}

	public AppNotificationBuilder SetDuration(AppNotificationDuration duration)
	{
		_duration = duration;
		return this;
	}

	public AppNotificationBuilder SetScenario(AppNotificationScenario value)
	{
		_scenario = value;
		return this;
	}

	public AppNotificationBuilder AddText(string text) => AddText(text, null!);

	public AppNotificationBuilder AddText(string text, AppNotificationTextProperties properties)
	{
		_texts.Add((text, properties));
		return this;
	}

	public AppNotificationBuilder SetAttributionText(string text) => SetAttributionText(text, string.Empty);

	public AppNotificationBuilder SetAttributionText(string text, string language)
	{
		_attribution = text;
		_attributionLanguage = language;
		return this;
	}

	public AppNotificationBuilder SetInlineImage(Uri imageUri) =>
		SetInlineImage(imageUri, AppNotificationImageCrop.Default, string.Empty);

	public AppNotificationBuilder SetInlineImage(Uri imageUri, AppNotificationImageCrop imageCrop) =>
		SetInlineImage(imageUri, imageCrop, string.Empty);

	public AppNotificationBuilder SetInlineImage(Uri imageUri, AppNotificationImageCrop imagecrop, string alternateText)
		=> Image(null, imageUri, imagecrop, alternateText);

	public AppNotificationBuilder SetAppLogoOverride(Uri imageUri) =>
		SetAppLogoOverride(imageUri, AppNotificationImageCrop.Default, string.Empty);

	public AppNotificationBuilder SetAppLogoOverride(Uri imageUri, AppNotificationImageCrop imageCrop) =>
		SetAppLogoOverride(imageUri, imageCrop, string.Empty);

	public AppNotificationBuilder SetAppLogoOverride(Uri imageUri, AppNotificationImageCrop imageCrop, string alternateText)
		=> Image("appLogoOverride", imageUri, imageCrop, alternateText);

	public AppNotificationBuilder SetHeroImage(Uri imageUri) => SetHeroImage(imageUri, string.Empty);

	public AppNotificationBuilder SetHeroImage(Uri imageUri, string alternateText) =>
		Image("hero", imageUri, AppNotificationImageCrop.Default, alternateText);

	public AppNotificationBuilder SetAudioUri(Uri audioUri) => SetAudioUri(audioUri, AppNotificationAudioLooping.None);

	public AppNotificationBuilder SetAudioUri(Uri audioUri, AppNotificationAudioLooping loop) =>
		Audio(audioUri.OriginalString, loop);

	public AppNotificationBuilder SetAudioEvent(AppNotificationSoundEvent appNotificationSoundEvent) =>
		SetAudioEvent(appNotificationSoundEvent, AppNotificationAudioLooping.None);

	public AppNotificationBuilder SetAudioEvent(
		AppNotificationSoundEvent appNotificationSoundEvent, AppNotificationAudioLooping loop) =>
		Audio("ms-winsoundevent:" + SoundName(appNotificationSoundEvent), loop);

	public AppNotificationBuilder MuteAudio()
	{
		_audio = new XElement("audio", new XAttribute("silent", "true"));
		return this;
	}

	public AppNotificationBuilder AddTextBox(string id) => AddTextBox(id, string.Empty, string.Empty);

	public AppNotificationBuilder AddTextBox(string id, string placeHolderText, string title)
	{
		var input = new XElement("input", new XAttribute("id", id), new XAttribute("type", "text"));
		if (!string.IsNullOrEmpty(placeHolderText))
			input.Add(new XAttribute("placeHolderContent", placeHolderText));
		if (!string.IsNullOrEmpty(title))
			input.Add(new XAttribute("title", title));
		_inputs.Add(input);
		return this;
	}

	public AppNotificationBuilder AddButton(AppNotificationButton value)
	{
		if (value == null)
			throw new ArgumentNullException(nameof(value));
		var action = new XElement("action",
			new XAttribute("content", value.Content),
			new XAttribute("arguments", value.InvokeUri != null
				? value.InvokeUri.OriginalString : NotificationArguments.Encode(value.Arguments)),
			new XAttribute("activationType", value.InvokeUri != null ? "protocol" : "foreground"));
		if (value.InvokeUri != null && value.TargetAppId.Length > 0)
			action.Add(new XAttribute("protocolActivationTargetApplicationPfn", value.TargetAppId));
		if (value.Icon != null)
			action.Add(new XAttribute("imageUri", value.Icon.OriginalString));
		if (value.InputId.Length > 0)
			action.Add(new XAttribute("hint-inputId", value.InputId));
		if (value.ToolTip.Length > 0)
			action.Add(new XAttribute("hint-toolTip", value.ToolTip));
		if (value.ContextMenuPlacement)
			action.Add(new XAttribute("placement", "contextMenu"));
		if (value.ButtonStyle != AppNotificationButtonStyle.Default)
			action.Add(new XAttribute("hint-buttonStyle", value.ButtonStyle.ToString()));
		_actions.Add(action);
		return this;
	}

	public AppNotificationBuilder AddComboBox(AppNotificationComboBox value)
	{
		if (value == null)
			throw new ArgumentNullException(nameof(value));
		var input = new XElement("input", new XAttribute("id", value.Id), new XAttribute("type", "selection"));
		if (value.Title.Length > 0)
			input.Add(new XAttribute("title", value.Title));
		if (value.SelectedItem.Length > 0)
			input.Add(new XAttribute("defaultInput", value.SelectedItem));
		foreach (var item in value.Items)
			input.Add(new XElement("selection", new XAttribute("id", item.Key), new XAttribute("content", item.Value)));
		_inputs.Add(input);
		return this;
	}

	public AppNotificationBuilder AddProgressBar(AppNotificationProgressBar value)
	{
		_progress.Add(value ?? throw new ArgumentNullException(nameof(value)));
		return this;
	}

	public AppNotificationBuilder SetTag(string value)
	{
		_tag = value;
		return this;
	}

	public AppNotificationBuilder SetGroup(string group)
	{
		_group = group;
		return this;
	}

	public AppNotification BuildNotification()
	{
		var toast = new XElement("toast");
		if (_arguments.Count > 0)
			toast.Add(new XAttribute("launch", NotificationArguments.Encode(_arguments)));
		if (_duration == AppNotificationDuration.Long)
			toast.Add(new XAttribute("duration", "long"));
		if (_scenario != AppNotificationScenario.Default)
			toast.Add(new XAttribute("scenario", Scenario(_scenario)));
		if (_timestamp != null)
			toast.Add(new XAttribute("displayTimestamp", _timestamp.Value.UtcDateTime.ToString(
				"yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)));

		var binding = new XElement("binding", new XAttribute("template", "ToastGeneric"));
		foreach (var (text, properties) in _texts)
		{
			var element = new XElement("text", text);
			if (properties != null)
			{
				if (properties.Language.Length > 0)
					element.Add(new XAttribute("lang", properties.Language));
				if (properties.MaxLines > 0)
					element.Add(new XAttribute("hint-maxLines", properties.MaxLines.ToString(CultureInfo.InvariantCulture)));
				if (properties.IncomingCallAlignment)
					element.Add(new XAttribute("hint-callScenarioCenterAlign", "true"));
			}
			binding.Add(element);
		}
		if (_attribution != null)
		{
			var attribution = new XElement("text", new XAttribute("placement", "attribution"), _attribution);
			if (!string.IsNullOrEmpty(_attributionLanguage))
				attribution.Add(new XAttribute("lang", _attributionLanguage));
			binding.Add(attribution);
		}
		binding.Add(_images);
		foreach (var bar in _progress)
			binding.Add(Progress(bar));
		toast.Add(new XElement("visual", binding));

		if (_inputs.Count > 0 || _actions.Count > 0)
		{
			var actions = new XElement("actions");
			actions.Add(_inputs);
			actions.Add(_actions);
			toast.Add(actions);
		}
		if (_audio != null)
			toast.Add(_audio);

		return new AppNotification(toast.ToString(SaveOptions.DisableFormatting)) { Tag = _tag, Group = _group };
	}

	AppNotificationBuilder Image(string? placement, Uri imageUri, AppNotificationImageCrop crop, string alternateText)
	{
		var image = new XElement("image", new XAttribute("src", imageUri.OriginalString));
		if (placement != null)
			image.Add(new XAttribute("placement", placement));
		if (crop == AppNotificationImageCrop.Circle)
			image.Add(new XAttribute("hint-crop", "circle"));
		if (!string.IsNullOrEmpty(alternateText))
			image.Add(new XAttribute("alt", alternateText));
		_images.Add(image);
		return this;
	}

	AppNotificationBuilder Audio(string source, AppNotificationAudioLooping loop)
	{
		_audio = new XElement("audio", new XAttribute("src", source));
		if (loop == AppNotificationAudioLooping.Loop)
			_audio.Add(new XAttribute("loop", "true"));
		return this;
	}

	static XElement Progress(AppNotificationProgressBar bar)
	{
		string Field(bool bound, string name, string value) => bound ? "{" + name + "}" : value;
		var progress = new XElement("progress",
			new XAttribute("value", Field(bar.ValueBound, "progressValue",
				bar.Value.ToString("R", CultureInfo.InvariantCulture))),
			new XAttribute("status", Field(bar.StatusBound, "progressStatus", bar.Status)));
		if (bar.TitleBound || bar.Title.Length > 0)
			progress.Add(new XAttribute("title", Field(bar.TitleBound, "progressTitle", bar.Title)));
		if (bar.ValueStringOverrideBound || bar.ValueStringOverride.Length > 0)
			progress.Add(new XAttribute("valueStringOverride",
				Field(bar.ValueStringOverrideBound, "progressValueString", bar.ValueStringOverride)));
		return progress;
	}

	static string Scenario(AppNotificationScenario scenario) => scenario switch
	{
		AppNotificationScenario.Reminder => "reminder",
		AppNotificationScenario.Alarm => "alarm",
		AppNotificationScenario.IncomingCall => "incomingCall",
		AppNotificationScenario.Urgent => "urgent",
		_ => "default",
	};

	static string SoundName(AppNotificationSoundEvent sound)
	{
		string name = sound.ToString();
		if (name.StartsWith("Alarm", StringComparison.Ordinal) || name.StartsWith("Call", StringComparison.Ordinal))
			return "Notification.Looping." + name;
		return "Notification." + name;
	}
}
