using System;
using System.Collections.Generic;

namespace Microsoft.Windows.AppNotifications.Builder;

/// <summary>A button of a notification; its arguments come back with <c>NotificationInvoked</c>.</summary>
public sealed class AppNotificationButton
{
	public AppNotificationButton()
	{
		Content = string.Empty;
	}

	public AppNotificationButton(string content)
	{
		Content = content ?? throw new ArgumentNullException(nameof(content));
	}

	public string Content { get; set; }

	public IDictionary<string, string> Arguments { get; set; } = new Dictionary<string, string>();

	public AppNotificationButtonStyle ButtonStyle { get; set; }

	public bool ContextMenuPlacement { get; set; }

	public Uri? Icon { get; set; }

	public string InputId { get; set; } = string.Empty;

	public Uri? InvokeUri { get; set; }

	public string TargetAppId { get; set; } = string.Empty;

	public string ToolTip { get; set; } = string.Empty;

	/// <summary>Style and tooltip are written to the payload; a backend may ignore them.</summary>
	public static bool IsButtonStyleSupported() => true;

	public static bool IsToolTipSupported() => true;

	public AppNotificationButton AddArgument(string key, string value)
	{
		Arguments[key] = value;
		return this;
	}

	public AppNotificationButton SetIcon(Uri value)
	{
		Icon = value;
		return this;
	}

	public AppNotificationButton SetToolTip(string value)
	{
		ToolTip = value;
		return this;
	}

	public AppNotificationButton SetContextMenuPlacement()
	{
		ContextMenuPlacement = true;
		return this;
	}

	public AppNotificationButton SetButtonStyle(AppNotificationButtonStyle value)
	{
		ButtonStyle = value;
		return this;
	}

	public AppNotificationButton SetInputId(string value)
	{
		InputId = value;
		return this;
	}

	public AppNotificationButton SetInvokeUri(Uri protocolUri)
	{
		InvokeUri = protocolUri;
		return this;
	}

	public AppNotificationButton SetInvokeUri(Uri protocolUri, string targetAppId)
	{
		InvokeUri = protocolUri;
		TargetAppId = targetAppId;
		return this;
	}
}

public sealed class AppNotificationComboBox
{
	public AppNotificationComboBox(string id)
	{
		Id = id ?? throw new ArgumentNullException(nameof(id));
	}

	internal string Id { get; }

	public IDictionary<string, string> Items { get; set; } = new Dictionary<string, string>();

	public string SelectedItem { get; set; } = string.Empty;

	public string Title { get; set; } = string.Empty;

	public AppNotificationComboBox AddItem(string id, string content)
	{
		Items[id] = content;
		return this;
	}

	public AppNotificationComboBox SetTitle(string value)
	{
		Title = value;
		return this;
	}

	public AppNotificationComboBox SetSelectedItem(string id)
	{
		SelectedItem = id;
		return this;
	}
}

/// <summary>
/// A progress bar of a notification. <c>Bind*</c> makes the field follow the data sent with
/// <c>AppNotificationManager.UpdateAsync</c>.
/// </summary>
public sealed class AppNotificationProgressBar
{
	public AppNotificationProgressBar()
	{
	}

	internal bool TitleBound { get; private set; }

	internal bool StatusBound { get; private set; }

	internal bool ValueBound { get; private set; }

	internal bool ValueStringOverrideBound { get; private set; }

	public string Status { get; set; } = string.Empty;

	public string Title { get; set; } = string.Empty;

	public double Value { get; set; }

	public string ValueStringOverride { get; set; } = string.Empty;

	public AppNotificationProgressBar SetTitle(string value)
	{
		Title = value;
		return this;
	}

	public AppNotificationProgressBar BindTitle()
	{
		TitleBound = true;
		return this;
	}

	public AppNotificationProgressBar SetStatus(string value)
	{
		Status = value;
		return this;
	}

	public AppNotificationProgressBar BindStatus()
	{
		StatusBound = true;
		return this;
	}

	public AppNotificationProgressBar SetValue(double value)
	{
		Value = value;
		return this;
	}

	public AppNotificationProgressBar BindValue()
	{
		ValueBound = true;
		return this;
	}

	public AppNotificationProgressBar SetValueStringOverride(string value)
	{
		ValueStringOverride = value;
		return this;
	}

	public AppNotificationProgressBar BindValueStringOverride()
	{
		ValueStringOverrideBound = true;
		return this;
	}
}

public sealed class AppNotificationTextProperties
{
	public AppNotificationTextProperties()
	{
	}

	public bool IncomingCallAlignment { get; set; }

	public string Language { get; set; } = string.Empty;

	public int MaxLines { get; set; }

	public AppNotificationTextProperties SetLanguage(string value)
	{
		Language = value;
		return this;
	}

	public AppNotificationTextProperties SetIncomingCallAlignment()
	{
		IncomingCallAlignment = true;
		return this;
	}

	public AppNotificationTextProperties SetMaxLines(int value)
	{
		MaxLines = value;
		return this;
	}
}
