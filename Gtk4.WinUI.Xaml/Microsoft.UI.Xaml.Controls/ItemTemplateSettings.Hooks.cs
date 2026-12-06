using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

public partial class ListViewItem
{
	readonly ListViewItemTemplateSettings _templateSettings = new ListViewItemTemplateSettings();

	public ListViewItemTemplateSettings TemplateSettings => _templateSettings;
}

public partial class GridViewItem
{
	readonly GridViewItemTemplateSettings _templateSettings = new GridViewItemTemplateSettings();

	public GridViewItemTemplateSettings TemplateSettings => _templateSettings;
}

public partial class SplitView
{
	readonly SplitViewTemplateSettings _templateSettings = CreateSplitViewSettings();

	public static DependencyProperty TemplateSettingsProperty { get; } = DependencyProperty.Register(
		nameof(TemplateSettings), typeof(SplitViewTemplateSettings), typeof(SplitView), new PropertyMetadata(null!));

	public SplitViewTemplateSettings TemplateSettings => _templateSettings;

	static SplitViewTemplateSettings CreateSplitViewSettings()
	{
		var settings = new SplitViewTemplateSettings();
		settings.Set(320, 48);
		return settings;
	}
}

public partial class CalendarView
{
	readonly CalendarViewTemplateSettings _templateSettings = new CalendarViewTemplateSettings();

	public static DependencyProperty TemplateSettingsProperty { get; } = DependencyProperty.Register(
		nameof(TemplateSettings), typeof(CalendarViewTemplateSettings), typeof(CalendarView),
		new PropertyMetadata(null!));

	public CalendarViewTemplateSettings TemplateSettings => _templateSettings;

	void UpdateTemplateSettings(string header, bool hasBefore, bool hasAfter)
	{
		_templateSettings.HeaderText = header;
		_templateSettings.HasMoreContentBefore = hasBefore;
		_templateSettings.HasMoreContentAfter = hasAfter;
		_templateSettings.HasMoreViews = DisplayMode != CalendarViewDisplayMode.Decade;
		var first = (global::System.DayOfWeek)FirstDayOfWeek;
		string Day(int offset) => CalendarDates.Shortest((global::System.DayOfWeek)(((int)first + offset) % 7));
		_templateSettings.WeekDay1 = Day(0);
		_templateSettings.WeekDay2 = Day(1);
		_templateSettings.WeekDay3 = Day(2);
		_templateSettings.WeekDay4 = Day(3);
		_templateSettings.WeekDay5 = Day(4);
		_templateSettings.WeekDay6 = Day(5);
		_templateSettings.WeekDay7 = Day(6);
	}
}

public partial class MenuFlyoutItem
{
	readonly MenuFlyoutItemTemplateSettings _templateSettings = new MenuFlyoutItemTemplateSettings();

	public MenuFlyoutItemTemplateSettings TemplateSettings
	{
		get
		{
			UpdateTemplateSettings();
			return _templateSettings;
		}
	}

	/// <summary>The accelerator text is as wide as the text measures; no accelerator, no width.</summary>
	void UpdateTemplateSettings()
	{
		string text = AcceleratorText;
		if (string.IsNullOrEmpty(text))
		{
			_templateSettings.KeyboardAcceleratorTextMinWidth = 0;
			return;
		}
		var measure = new TextBlock { Text = text };
		measure.Measure(new global::Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
		_templateSettings.KeyboardAcceleratorTextMinWidth = measure.DesiredSize.Width;
	}
}

public partial class CommandBar
{
	readonly CommandBarTemplateSettings _commandBarTemplateSettings = new CommandBarTemplateSettings();

	public CommandBarTemplateSettings CommandBarTemplateSettings => _commandBarTemplateSettings;
}
