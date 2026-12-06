using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The card of a picker presenter: a title row, the content (columns or a list) and the accept and dismiss buttons,
/// inside the frame that follows the presenter's Background, BorderBrush, Padding ...
/// </summary>
sealed class PickerSurface
{
	readonly TextBlock _title = new TextBlock
	{
		Name = "TitleText", FontSize = 14, Margin = new Thickness(0, 0, 0, 8), Visibility = Visibility.Collapsed,
	};
	readonly Grid _layout = new Grid();
	Grid? _buttons;

	public PickerSurface(Control owner)
	{
		_layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		_layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		Grid.SetRow(Body, 1);
		_layout.Children.Add(_title);
		_layout.Children.Add(Body);
		Frame = new PresenterFrame(owner, _layout);
	}

	public PresenterFrame Frame { get; }

	/// <summary>The surface of a picker presenter, null for any other control.</summary>
	public static PickerSurface? Of(Control? presenter) => presenter switch
	{
		DatePickerFlyoutPresenter p => p.Surface,
		TimePickerFlyoutPresenter p => p.Surface,
		ListPickerFlyoutPresenter p => p.Surface,
		PickerFlyoutPresenter p => p.Surface,
		_ => null,
	};

	/// <summary>Where the content of the picker goes.</summary>
	public Border Body { get; } = new Border { Name = "ContentRoot" };

	public Button? Accept { get; private set; }

	public Button? Dismiss { get; private set; }

	/// <summary>The title of the flyout and the buttons (when it shows any) are put in place.</summary>
	public void Attach(PickerFlyoutBase flyout, bool showButtons)
	{
		string title = PickerFlyoutBase.GetTitle(flyout);
		_title.Text = title;
		_title.Visibility = string.IsNullOrEmpty(title) ? Visibility.Collapsed : Visibility.Visible;
		if (_buttons != null)
		{
			_layout.Children.Remove(_buttons);
			_buttons = null;
			Accept = Dismiss = null;
		}
		if (!showButtons)
			return;
		_buttons = PickerButtons.Create(flyout, out var accept, out var dismiss);
		Accept = accept;
		Dismiss = dismiss;
		Grid.SetRow(_buttons, 2);
		_layout.Children.Add(_buttons);
	}
}

/// <summary>The control a <see cref="DatePickerFlyout"/> shows: the month, day and year columns and the buttons.</summary>
public sealed class DatePickerFlyoutPresenter : Control
{
	internal DatePickerFlyoutPresenter()
	{
		Surface = new PickerSurface(this);
		RefreshStyle();
	}

	public static DependencyProperty IsDefaultShadowEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsDefaultShadowEnabled), typeof(bool), typeof(DatePickerFlyoutPresenter), new PropertyMetadata(true));

	/// <summary>Stored only: the flyout card of the GTK overlay is drawn without a drop shadow.</summary>
	public bool IsDefaultShadowEnabled
	{
		get => (bool)GetValue(IsDefaultShadowEnabledProperty);
		set => SetValue(IsDefaultShadowEnabledProperty, value);
	}

	internal PickerSurface Surface { get; }

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { Surface.Frame.Border };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		Surface.Frame.Apply(this, dp);
	}
}

/// <summary>The control a <see cref="TimePickerFlyout"/> shows: the hour, minute and period columns and the buttons.</summary>
public sealed class TimePickerFlyoutPresenter : Control
{
	internal TimePickerFlyoutPresenter()
	{
		Surface = new PickerSurface(this);
		RefreshStyle();
	}

	public static DependencyProperty IsDefaultShadowEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsDefaultShadowEnabled), typeof(bool), typeof(TimePickerFlyoutPresenter), new PropertyMetadata(true));

	/// <summary>Stored only: the flyout card of the GTK overlay is drawn without a drop shadow.</summary>
	public bool IsDefaultShadowEnabled
	{
		get => (bool)GetValue(IsDefaultShadowEnabledProperty);
		set => SetValue(IsDefaultShadowEnabledProperty, value);
	}

	internal PickerSurface Surface { get; }

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { Surface.Frame.Border };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		Surface.Frame.Apply(this, dp);
	}
}

/// <summary>The control a <see cref="ListPickerFlyout"/> shows: its list and, for a multiple selection, the buttons.</summary>
public sealed class ListPickerFlyoutPresenter : Control
{
	internal ListPickerFlyoutPresenter()
	{
		Surface = new PickerSurface(this);
		RefreshStyle();
	}

	internal PickerSurface Surface { get; }

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { Surface.Frame.Border };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		Surface.Frame.Apply(this, dp);
	}
}

/// <summary>The control a <see cref="PickerFlyout"/> shows its Content in, with the buttons when it has them.</summary>
public sealed class PickerFlyoutPresenter : ContentControl
{
	readonly ContentPresenter _content = new ContentPresenter { Name = "ContentPresenter" };

	internal PickerFlyoutPresenter()
	{
		Surface = new PickerSurface(this);
		Surface.Body.Child = _content;
		RefreshStyle();
	}

	internal PickerSurface Surface { get; }

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { Surface.Frame.Border };

	internal override void PresentContent(object? content)
	{
		_content.ContentTemplate = ContentTemplate;
		_content.ContentTemplateSelector = ContentTemplateSelector;
		_content.Content = content!;
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		Surface.Frame.Apply(this, dp);
	}
}

[GenericStyleProvider]
static class PickerPresenterStyles
{
	static void Register()
	{
		GenericStyles.Register(typeof(DatePickerFlyoutPresenter), () => Card(typeof(DatePickerFlyoutPresenter)));
		GenericStyles.Register(typeof(TimePickerFlyoutPresenter), () => Card(typeof(TimePickerFlyoutPresenter)));
		GenericStyles.Register(typeof(ListPickerFlyoutPresenter), () => Card(typeof(ListPickerFlyoutPresenter)));
		GenericStyles.Register(typeof(PickerFlyoutPresenter), () => Card(typeof(PickerFlyoutPresenter)));
	}

	static Style Card(Type target)
	{
		var style = new Style(target);
		style.Setters.Add(new Setter(Control.BackgroundProperty, new ThemeRef("SolidBackgroundFillColorSecondaryBrush")));
		style.Setters.Add(new Setter(Control.BorderBrushProperty, new ThemeRef("SurfaceStrokeColorFlyoutBrush")));
		style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
		style.Setters.Add(new Setter(Control.CornerRadiusProperty, new CornerRadius(8)));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12)));
		style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 200.0));
		return style;
	}
}
