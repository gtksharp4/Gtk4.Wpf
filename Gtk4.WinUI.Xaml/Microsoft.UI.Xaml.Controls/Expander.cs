using System.Collections.Generic;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public enum ExpandDirection
{
	Down = 0,
	Up = 1,
}

public sealed class ExpanderExpandingEventArgs
{
	internal ExpanderExpandingEventArgs()
	{
	}
}

public sealed class ExpanderCollapsedEventArgs
{
	internal ExpanderCollapsedEventArgs()
	{
	}
}

/// <summary>
/// A header row that shows or hides the content (below it, or above with ExpandDirection Up). A non-element Header
/// is shown through HeaderTemplate or its ToString.
/// </summary>
public partial class Expander : ContentControl
{
	readonly Border _frame = new Border { CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1) };
	readonly Grid _grid = new Grid();
	readonly Grid _headerRow = new Grid { MinHeight = 48 };
	readonly ContentPresenter _header = new ContentPresenter
	{
		VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
		Margin = new Thickness(16, 0, 0, 0),
	};
	readonly TextBlock _chevron = new TextBlock
	{
		FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 16, 0),
	};
	readonly Border _contentHost = new Border { Padding = new Thickness(16), Visibility = Visibility.Collapsed };
	readonly ContentPresenter _content = new ContentPresenter();
	TypedEventHandler<Expander, ExpanderExpandingEventArgs>? _expanding;
	TypedEventHandler<Expander, ExpanderCollapsedEventArgs>? _collapsed;

	public Expander()
	{
		_headerRow.ColumnDefinitions.Add(new ColumnDefinition());
		_headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetColumn(_chevron, 1);
		_headerRow.Children.Add(_header);
		_headerRow.Children.Add(_chevron);
		_headerRow.Background = FluentBrush.Transparent;
		_contentHost.Child = _content;
		_grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_grid.Children.Add(_headerRow);
		_grid.Children.Add(_contentHost);
		_frame.Child = _grid;
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _frame);
		_headerRow.Tapped += (s, e) =>
		{
			if (IsEnabled)
				IsExpanded = !IsExpanded;
		};
		HorizontalContentAlignment = HorizontalAlignment.Stretch;
		HorizontalAlignment = HorizontalAlignment.Left;
		Update();
	}

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(Expander), new PropertyMetadata(null!));

	public static DependencyProperty IsExpandedProperty { get; } = DependencyProperty.Register(
		nameof(IsExpanded), typeof(bool), typeof(Expander), new PropertyMetadata(false));

	public static DependencyProperty ExpandDirectionProperty { get; } = DependencyProperty.Register(
		nameof(ExpandDirection), typeof(ExpandDirection), typeof(Expander), new PropertyMetadata(ExpandDirection.Down));

	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public bool IsExpanded
	{
		get => (bool)GetValue(IsExpandedProperty);
		set => SetValue(IsExpandedProperty, value);
	}

	public ExpandDirection ExpandDirection
	{
		get => (ExpandDirection)GetValue(ExpandDirectionProperty);
		set => SetValue(ExpandDirectionProperty, value);
	}

	public event TypedEventHandler<Expander, ExpanderExpandingEventArgs> Expanding
	{
		add => _expanding += value;
		remove => _expanding -= value;
	}

	public event TypedEventHandler<Expander, ExpanderCollapsedEventArgs> Collapsed
	{
		add => _collapsed += value;
		remove => _collapsed -= value;
	}

	/// <summary>The row that toggles the expander when tapped.</summary>
	internal UIElement HeaderRow => _headerRow;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _frame };

	internal override void PresentContent(object? content)
	{
		_content.ContentTemplate = ContentTemplate;
		_content.ContentTemplateSelector = ContentTemplateSelector;
		_content.Content = content!;
		UpdateTemplateSettings();
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme) => Update();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == HeaderProperty)
			_header.Content = value!;
		else if (dp == IsExpandedProperty)
		{
			Update();
			if ((bool)value!) _expanding?.Invoke(this, new ExpanderExpandingEventArgs());
			else _collapsed?.Invoke(this, new ExpanderCollapsedEventArgs());
		}
		else if (dp == HeaderTemplateProperty)
			_header.ContentTemplate = (DataTemplate)value!;
		else if (dp == HeaderTemplateSelectorProperty)
			_header.ContentTemplateSelector = (DataTemplateSelector)value!;
		else if (dp == ExpandDirectionProperty)
			Update();
	}

	void Update()
	{
		bool up = ExpandDirection == ExpandDirection.Up;
		Grid.SetRow(_headerRow, up ? 1 : 0);
		Grid.SetRow(_contentHost, up ? 0 : 1);
		_contentHost.Visibility = IsExpanded ? Visibility.Visible : Visibility.Collapsed;
		_chevron.Text = IsExpanded == up ? "\u2304" : "\u2303";
		_frame.Background = FluentBrush.Get(this, "CardBackgroundFillColorDefaultBrush");
		_frame.BorderBrush = FluentBrush.Get(this, "CardStrokeColorDefaultBrush");
		UpdateTemplateSettings();
	}
}
