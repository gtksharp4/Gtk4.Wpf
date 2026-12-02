// Contract stub: the phase-1 public API of Gtk4.WinUI.Xaml controls.
using System;
using System.Collections;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls
{
	public enum Orientation { Vertical = 0, Horizontal = 1 }

	public class Control : FrameworkElement
	{
		protected Control() { }
		public Brush Foreground { get; set; }
		public Brush Background { get; set; }
		public Thickness Padding { get; set; }
		public double FontSize { get; set; }
		public Windows.UI.Text.FontWeight FontWeight { get; set; }
		public bool IsEnabled { get; set; }
		public CornerRadius CornerRadius { get; set; }
		public HorizontalAlignment HorizontalContentAlignment { get; set; }
	}

	[Markup.ContentProperty(Name = "Content")]
	public class ContentControl : Control
	{
		public ContentControl() { }
		public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register("Content", typeof(object), typeof(ContentControl), new PropertyMetadata(null));
		public object Content { get; set; }
	}

	[Markup.ContentProperty(Name = "Content")]
	public class UserControl : Control
	{
		public UserControl() { }
		public UIElement Content { get; set; }
	}

	public class Page : UserControl
	{
		public Page() { }
		public Frame Frame { get; }
		public Navigation.NavigationCacheMode NavigationCacheMode { get; set; }
		protected virtual void OnNavigatedTo(Navigation.NavigationEventArgs e) { }
	}

	public class Frame : ContentControl
	{
		public Frame() { }
		public bool Navigate(Type sourcePageType) => true;
		public bool CanGoBack { get; }
		public event Navigation.NavigatedEventHandler Navigated;
	}

	[Markup.ContentProperty(Name = "Children")]
	public class Panel : FrameworkElement
	{
		protected Panel() { }
		public UIElementCollection Children { get; } = new UIElementCollection();
		public Brush Background { get; set; }
	}

	public sealed class UIElementCollection : List<UIElement>
	{
		internal UIElementCollection() { }
	}

	public class StackPanel : Panel
	{
		public StackPanel() { }
		public Orientation Orientation { get; set; }
		public double Spacing { get; set; }
		public Thickness Padding { get; set; }
	}

	public class Grid : Panel
	{
		public Grid() { }
		public RowDefinitionCollection RowDefinitions { get; } = new RowDefinitionCollection();
		public ColumnDefinitionCollection ColumnDefinitions { get; } = new ColumnDefinitionCollection();
		public double RowSpacing { get; set; }
		public static DependencyProperty RowProperty { get; } = DependencyProperty.RegisterAttached("Row", typeof(int), typeof(Grid), new PropertyMetadata(0));
		public static DependencyProperty ColumnProperty { get; } = DependencyProperty.RegisterAttached("Column", typeof(int), typeof(Grid), new PropertyMetadata(0));
		public static int GetRow(FrameworkElement element) => (int)(element.GetValue(RowProperty) ?? 0);
		public static void SetRow(FrameworkElement element, int value) => element.SetValue(RowProperty, value);
		public static int GetColumn(FrameworkElement element) => (int)(element.GetValue(ColumnProperty) ?? 0);
		public static void SetColumn(FrameworkElement element, int value) => element.SetValue(ColumnProperty, value);
	}

	[Markup.ContentProperty(Name = "Height")]
	public sealed class RowDefinition : DependencyObject { public RowDefinition() { } public GridLength Height { get; set; } public double MinHeight { get; set; } }

	[Markup.ContentProperty(Name = "Width")]
	public sealed class ColumnDefinition : DependencyObject { public ColumnDefinition() { } public GridLength Width { get; set; } public double MinWidth { get; set; } }

	public sealed class RowDefinitionCollection : List<RowDefinition> { internal RowDefinitionCollection() { } }
	public sealed class ColumnDefinitionCollection : List<ColumnDefinition> { internal ColumnDefinitionCollection() { } }

	public class Button : Primitives.ButtonBase { public Button() { } }

	[Markup.ContentProperty(Name = "Inlines")]
	public sealed class TextBlock : FrameworkElement
	{
		public TextBlock() { }
		public static DependencyProperty TextProperty { get; } = DependencyProperty.Register("Text", typeof(string), typeof(TextBlock), new PropertyMetadata(""));
		public string Text { get; set; }
		public double FontSize { get; set; }
		public Brush Foreground { get; set; }
		public Windows.UI.Text.FontWeight FontWeight { get; set; }
		public TextWrapping TextWrapping { get; set; }
		public Documents.InlineCollection Inlines { get; } = new Documents.InlineCollection();
	}

	[Markup.ContentProperty(Name = "Content")]
	public class TitleBar : Control
	{
		public TitleBar() { }
		public string Title { get; set; }
		public IconSource IconSource { get; set; }
		public UIElement Content { get; set; }
		public bool IsBackButtonVisible { get; set; }
		public event Windows.Foundation.TypedEventHandler<TitleBar, object> BackRequested;
	}

	public class IconSource : DependencyObject { protected IconSource() { } public Brush Foreground { get; set; } }
	public class ImageIconSource : IconSource { public ImageIconSource() { } public ImageSource ImageSource { get; set; } }
	public sealed class XamlControlsResources : ResourceDictionary { public XamlControlsResources() { } public bool UseCompactResources { get; set; } }
}

namespace Microsoft.UI.Xaml.Controls.Primitives
{
	public class ButtonBase : ContentControl
	{
		protected ButtonBase() { }
		public event RoutedEventHandler Click;
		public System.Windows.Input.ICommand Command { get; set; }
		public object CommandParameter { get; set; }
	}
}
