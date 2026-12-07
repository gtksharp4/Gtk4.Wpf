using System;
using System.Windows.Input;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A modal dialog drawn in the window over a smoke layer (never an OS window). One dialog can be open per window.
/// <see cref="ShowAsync()"/> completes with the button that closed it. Style properties of the buttons and
/// <c>TitleTemplate</c> are not implemented before the styling phase.
/// </summary>
public partial class ContentDialog : ContentControl
{
	TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>? _primaryClick;
	TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>? _secondaryClick;
	TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>? _closeClick;
	TypedEventHandler<ContentDialog, ContentDialogClosingEventArgs>? _closing;
	TypedEventHandler<ContentDialog, ContentDialogClosedEventArgs>? _closed;
	TypedEventHandler<ContentDialog, ContentDialogOpenedEventArgs>? _opened;

	public ContentDialog()
	{
		((WpfC.ContentControl)Peer).HorizontalContentAlignment = Wpf.HorizontalAlignment.Stretch;
		((WpfC.ContentControl)Peer).VerticalContentAlignment = Wpf.VerticalAlignment.Stretch;
		Peer.Visibility = Wpf.Visibility.Collapsed;
	}

	public static DependencyProperty TitleProperty { get; } = DependencyProperty.Register(
		nameof(Title), typeof(object), typeof(ContentDialog), new PropertyMetadata(null!));

	public static DependencyProperty PrimaryButtonTextProperty { get; } = DependencyProperty.Register(
		nameof(PrimaryButtonText), typeof(string), typeof(ContentDialog), new PropertyMetadata(string.Empty));

	public static DependencyProperty SecondaryButtonTextProperty { get; } = DependencyProperty.Register(
		nameof(SecondaryButtonText), typeof(string), typeof(ContentDialog), new PropertyMetadata(string.Empty));

	public static DependencyProperty CloseButtonTextProperty { get; } = DependencyProperty.Register(
		nameof(CloseButtonText), typeof(string), typeof(ContentDialog), new PropertyMetadata(string.Empty));

	public static DependencyProperty DefaultButtonProperty { get; } = DependencyProperty.Register(
		nameof(DefaultButton), typeof(ContentDialogButton), typeof(ContentDialog),
		new PropertyMetadata(ContentDialogButton.None));

	public static DependencyProperty IsPrimaryButtonEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsPrimaryButtonEnabled), typeof(bool), typeof(ContentDialog), new PropertyMetadata(true));

	public static DependencyProperty IsSecondaryButtonEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsSecondaryButtonEnabled), typeof(bool), typeof(ContentDialog), new PropertyMetadata(true));

	public static DependencyProperty FullSizeDesiredProperty { get; } = DependencyProperty.Register(
		nameof(FullSizeDesired), typeof(bool), typeof(ContentDialog), new PropertyMetadata(false));

	public static DependencyProperty PrimaryButtonCommandProperty { get; } = DependencyProperty.Register(
		nameof(PrimaryButtonCommand), typeof(ICommand), typeof(ContentDialog), new PropertyMetadata(null!));

	public static DependencyProperty PrimaryButtonCommandParameterProperty { get; } = DependencyProperty.Register(
		nameof(PrimaryButtonCommandParameter), typeof(object), typeof(ContentDialog), new PropertyMetadata(null!));

	public static DependencyProperty SecondaryButtonCommandProperty { get; } = DependencyProperty.Register(
		nameof(SecondaryButtonCommand), typeof(ICommand), typeof(ContentDialog), new PropertyMetadata(null!));

	public static DependencyProperty SecondaryButtonCommandParameterProperty { get; } = DependencyProperty.Register(
		nameof(SecondaryButtonCommandParameter), typeof(object), typeof(ContentDialog), new PropertyMetadata(null!));

	public static DependencyProperty CloseButtonCommandProperty { get; } = DependencyProperty.Register(
		nameof(CloseButtonCommand), typeof(ICommand), typeof(ContentDialog), new PropertyMetadata(null!));

	public static DependencyProperty CloseButtonCommandParameterProperty { get; } = DependencyProperty.Register(
		nameof(CloseButtonCommandParameter), typeof(object), typeof(ContentDialog), new PropertyMetadata(null!));

	/// <summary>The title: text, or an element.</summary>
	public object Title
	{
		get => GetValue(TitleProperty);
		set => SetValue(TitleProperty, value);
	}

	public string PrimaryButtonText
	{
		get => (string)GetValue(PrimaryButtonTextProperty);
		set => SetValue(PrimaryButtonTextProperty, value);
	}

	public string SecondaryButtonText
	{
		get => (string)GetValue(SecondaryButtonTextProperty);
		set => SetValue(SecondaryButtonTextProperty, value);
	}

	public string CloseButtonText
	{
		get => (string)GetValue(CloseButtonTextProperty);
		set => SetValue(CloseButtonTextProperty, value);
	}

	public ContentDialogButton DefaultButton
	{
		get => (ContentDialogButton)GetValue(DefaultButtonProperty);
		set => SetValue(DefaultButtonProperty, value);
	}

	public bool IsPrimaryButtonEnabled
	{
		get => (bool)GetValue(IsPrimaryButtonEnabledProperty);
		set => SetValue(IsPrimaryButtonEnabledProperty, value);
	}

	public bool IsSecondaryButtonEnabled
	{
		get => (bool)GetValue(IsSecondaryButtonEnabledProperty);
		set => SetValue(IsSecondaryButtonEnabledProperty, value);
	}

	public bool FullSizeDesired
	{
		get => (bool)GetValue(FullSizeDesiredProperty);
		set => SetValue(FullSizeDesiredProperty, value);
	}

	public ICommand PrimaryButtonCommand
	{
		get => (ICommand)GetValue(PrimaryButtonCommandProperty);
		set => SetValue(PrimaryButtonCommandProperty, value);
	}

	public object PrimaryButtonCommandParameter
	{
		get => GetValue(PrimaryButtonCommandParameterProperty);
		set => SetValue(PrimaryButtonCommandParameterProperty, value);
	}

	public ICommand SecondaryButtonCommand
	{
		get => (ICommand)GetValue(SecondaryButtonCommandProperty);
		set => SetValue(SecondaryButtonCommandProperty, value);
	}

	public object SecondaryButtonCommandParameter
	{
		get => GetValue(SecondaryButtonCommandParameterProperty);
		set => SetValue(SecondaryButtonCommandParameterProperty, value);
	}

	public ICommand CloseButtonCommand
	{
		get => (ICommand)GetValue(CloseButtonCommandProperty);
		set => SetValue(CloseButtonCommandProperty, value);
	}

	public object CloseButtonCommandParameter
	{
		get => GetValue(CloseButtonCommandParameterProperty);
		set => SetValue(CloseButtonCommandParameterProperty, value);
	}

	public event TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs> PrimaryButtonClick
	{
		add => _primaryClick += value;
		remove => _primaryClick -= value;
	}

	public event TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs> SecondaryButtonClick
	{
		add => _secondaryClick += value;
		remove => _secondaryClick -= value;
	}

	public event TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs> CloseButtonClick
	{
		add => _closeClick += value;
		remove => _closeClick -= value;
	}

	public event TypedEventHandler<ContentDialog, ContentDialogClosingEventArgs> Closing
	{
		add => _closing += value;
		remove => _closing -= value;
	}

	public event TypedEventHandler<ContentDialog, ContentDialogClosedEventArgs> Closed
	{
		add => _closed += value;
		remove => _closed -= value;
	}

	public event TypedEventHandler<ContentDialog, ContentDialogOpenedEventArgs> Opened
	{
		add => _opened += value;
		remove => _opened -= value;
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == VisibilityProperty && !IsShown)
		{
			Peer.Visibility = Wpf.Visibility.Collapsed;
			return;
		}
		if (dp == TitleProperty || dp == PrimaryButtonTextProperty || dp == SecondaryButtonTextProperty
			|| dp == CloseButtonTextProperty || dp == DefaultButtonProperty || dp == IsPrimaryButtonEnabledProperty
			|| dp == IsSecondaryButtonEnabledProperty || dp == PrimaryButtonStyleProperty
			|| dp == SecondaryButtonStyleProperty || dp == CloseButtonStyleProperty || dp == TitleTemplateProperty)
			RefreshChrome();
	}
}
