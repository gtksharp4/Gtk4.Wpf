using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

[Markup.ContentProperty(Name = "Content")]
public class Flyout : FlyoutBase
{
	public Flyout()
	{
	}

	public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register(
		nameof(Content), typeof(UIElement), typeof(Flyout), new PropertyMetadata(null!));

	public static DependencyProperty FlyoutPresenterStyleProperty { get; } = DependencyProperty.Register(
		nameof(FlyoutPresenterStyle), typeof(Style), typeof(Flyout), new PropertyMetadata(null!));

	public UIElement Content
	{
		get => (UIElement)GetValue(ContentProperty);
		set => SetValue(ContentProperty, value);
	}

	/// <summary>The style of the <see cref="FlyoutPresenter"/> the flyout shows its Content in.</summary>
	public Style FlyoutPresenterStyle
	{
		get => (Style)GetValue(FlyoutPresenterStyleProperty);
		set => SetValue(FlyoutPresenterStyleProperty, value);
	}

	protected override Control CreatePresenter()
	{
		var presenter = new FlyoutPresenter();
		if (FlyoutPresenterStyle != null)
			presenter.Style = FlyoutPresenterStyle;
		presenter.Content = Content;
		return presenter;
	}

	internal override void OnPresenterClosed()
	{
		if (Presenter is FlyoutPresenter presenter)
			presenter.Content = null!;
	}
}
