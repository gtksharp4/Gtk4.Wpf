// Contract stub: the phase-1 public API of Gtk4.WinUI.Xaml (windowing, application, elements, resources, data).
using System;
using System.Collections;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml
{
	public enum ApplicationTheme { Light = 0, Dark = 1 }
	public enum ElementTheme { Default = 0, Light = 1, Dark = 2 }
	public enum Visibility { Visible = 0, Collapsed = 1 }
	public enum HorizontalAlignment { Left = 0, Center = 1, Right = 2, Stretch = 3 }
	public enum VerticalAlignment { Top = 0, Center = 1, Bottom = 2, Stretch = 3 }
	public enum TextWrapping { NoWrap = 1, Wrap = 2, WrapWholeWords = 3 }

	public delegate void ApplicationInitializationCallback(ApplicationInitializationCallbackParams p);
	public sealed class ApplicationInitializationCallbackParams { ApplicationInitializationCallbackParams() { } }

	public sealed class LaunchActivatedEventArgs
	{
		public string Arguments { get; } = "";
	}

	public class Application
	{
		public Application() { Current = this; }
		public static Application Current { get; private set; }
		public static void Start(ApplicationInitializationCallback callback) { }
		public ResourceDictionary Resources { get; set; }
		public ApplicationTheme RequestedTheme { get; set; }
		public void Exit() { }
		protected virtual void OnLaunched(LaunchActivatedEventArgs args) { }
	}

	[Markup.ContentProperty(Name = "Content")]
	public class Window
	{
		public Window() { }
		public UIElement Content { get; set; }
		public string Title { get; set; }
		public bool ExtendsContentIntoTitleBar { get; set; }
		public SystemBackdrop SystemBackdrop { get; set; }
		public Windowing.AppWindow AppWindow { get; }
		public void Activate() { }
		public void SetTitleBar(UIElement titleBar) { }
		public event Windows.Foundation.TypedEventHandler<object, WindowEventArgs> Closed;
	}

	public sealed class WindowEventArgs { public bool Handled { get; set; } }

	public class UIElement : DependencyObject
	{
		internal UIElement() { }
		public static DependencyProperty OpacityProperty { get; } = DependencyProperty.Register("Opacity", typeof(double), typeof(UIElement), new PropertyMetadata(1.0));
		public Visibility Visibility { get; set; }
		public double Opacity { get; set; }
		public event Input.TappedEventHandler Tapped;
	}

	public delegate void RoutedEventHandler(object sender, RoutedEventArgs e);
	public class RoutedEventArgs { public RoutedEventArgs() { } public object OriginalSource { get; } }

	public class FrameworkElement : UIElement
	{
		protected FrameworkElement() { }
		public static DependencyProperty WidthProperty { get; } = DependencyProperty.Register("Width", typeof(double), typeof(FrameworkElement), new PropertyMetadata(double.NaN));
		public static DependencyProperty MarginProperty { get; } = DependencyProperty.Register("Margin", typeof(Thickness), typeof(FrameworkElement), new PropertyMetadata(new Thickness()));
		public static DependencyProperty DataContextProperty { get; } = DependencyProperty.Register("DataContext", typeof(object), typeof(FrameworkElement), new PropertyMetadata(null));
		public double Width { get; set; }
		public double Height { get; set; }
		public Thickness Margin { get; set; }
		public HorizontalAlignment HorizontalAlignment { get; set; }
		public VerticalAlignment VerticalAlignment { get; set; }
		public string Name { get; set; }
		public object Tag { get; set; }
		public object DataContext { get; set; }
		public ElementTheme RequestedTheme { get; set; }
		public ElementTheme ActualTheme { get; }
		public event Windows.Foundation.TypedEventHandler<FrameworkElement, object> ActualThemeChanged;
		ResourceDictionary _resources;
		public ResourceDictionary Resources { get => _resources ??= new ResourceDictionary(); set => _resources = value; }
		public event RoutedEventHandler Loaded;
		public void SetBinding(DependencyProperty dp, Data.BindingBase binding) { }
	}

	public class ResourceDictionary : DependencyObject, IDictionary<object, object>
	{
		readonly Dictionary<object, object> _d = new Dictionary<object, object>();
		public ResourceDictionary() { }
		public Uri Source { get; set; }
		public IList<ResourceDictionary> MergedDictionaries { get; } = new List<ResourceDictionary>();
		public IDictionary<object, object> ThemeDictionaries { get; } = new Dictionary<object, object>();
		public object this[object key] { get => _d[key]; set => _d[key] = value; }
		public ICollection<object> Keys => _d.Keys;
		public ICollection<object> Values => _d.Values;
		public int Count => _d.Count;
		public bool IsReadOnly => false;
		public void Add(object key, object value) => _d.Add(key, value);
		public void Add(KeyValuePair<object, object> item) => _d.Add(item.Key, item.Value);
		public void Clear() => _d.Clear();
		public bool Contains(KeyValuePair<object, object> item) => _d.ContainsKey(item.Key);
		public bool ContainsKey(object key) => TryGetValue(key, out _);
		public void CopyTo(KeyValuePair<object, object>[] array, int arrayIndex) { }
		public IEnumerator<KeyValuePair<object, object>> GetEnumerator() => _d.GetEnumerator();
		public bool Remove(object key) => _d.Remove(key);
		public bool Remove(KeyValuePair<object, object> item) => _d.Remove(item.Key);
		public bool TryGetValue(object key, out object value)
		{
			if (_d.TryGetValue(key, out value)) return true;
			for (int i = MergedDictionaries.Count - 1; i >= 0; i--)
				if (MergedDictionaries[i].TryGetValue(key, out value)) return true;
			return false;
		}
		IEnumerator IEnumerable.GetEnumerator() => _d.GetEnumerator();
	}

	public sealed class PropertyPath : DependencyObject
	{
		public PropertyPath(string path) { Path = path; }
		public string Path { get; }
	}
}

namespace Microsoft.UI.Windowing
{
	public sealed class AppWindow
	{
		AppWindow() { }
		public string Title { get; set; }
		public void SetIcon(string iconPath) { }
	}
}

namespace Microsoft.UI.Composition.SystemBackdrops
{
	public enum MicaKind { Base = 0, BaseAlt = 1 }
}

namespace Microsoft.UI.Xaml.Input
{
	public sealed class TappedRoutedEventArgs : RoutedEventArgs { public TappedRoutedEventArgs() { } public bool Handled { get; set; } }
	public delegate void TappedEventHandler(object sender, TappedRoutedEventArgs e);
}

namespace Microsoft.UI.Xaml.Navigation
{
	public enum NavigationMode { New = 0, Back = 1, Forward = 2, Refresh = 3 }
	public enum NavigationCacheMode { Disabled = 0, Required = 1, Enabled = 2 }
	public sealed class NavigationEventArgs { public object Content { get; } public object Parameter { get; } public Type SourcePageType { get; } }
	public delegate void NavigatedEventHandler(object sender, NavigationEventArgs e);
}

namespace Microsoft.UI.Xaml.Markup
{
	[AttributeUsage(AttributeTargets.Class, Inherited = true)]
	public sealed class ContentPropertyAttribute : Attribute { public string Name; }

	public sealed class XamlBindingHelper
	{
		public static object ConvertValue(Type type, object value) => value;
	}

	public class XamlParseException : Exception
	{
		public XamlParseException() { }
		public XamlParseException(string message) : base(message) { }
		public XamlParseException(string message, Exception innerException) : base(message, innerException) { }
	}
}

namespace Microsoft.UI.Xaml.Data
{
	public class BindingBase : DependencyObject { public BindingBase() { } }
	public enum BindingMode { OneWay = 1, OneTime = 2, TwoWay = 3 }
	public enum RelativeSourceMode { None = 0, TemplatedParent = 1, Self = 2 }
	public sealed class RelativeSource : DependencyObject { public RelativeSource() { } public RelativeSourceMode Mode { get; set; } }
	public enum UpdateSourceTrigger { Default = 0, PropertyChanged = 1, Explicit = 2, LostFocus = 3 }
	public interface IValueConverter
	{
		object Convert(object value, Type targetType, object parameter, string language);
		object ConvertBack(object value, Type targetType, object parameter, string language);
	}
	public class Binding : BindingBase
	{
		public Binding() { }
		public PropertyPath Path { get; set; }
		public BindingMode Mode { get; set; }
		public object Source { get; set; }
		public string ElementName { get; set; }
		public IValueConverter Converter { get; set; }
		public object ConverterParameter { get; set; }
		public string ConverterLanguage { get; set; }
		public object FallbackValue { get; set; }
		public object TargetNullValue { get; set; }
		public UpdateSourceTrigger UpdateSourceTrigger { get; set; }
		public RelativeSource RelativeSource { get; set; }
	}
	public sealed class BindingOperations
	{
		public static List<(DependencyObject Target, DependencyProperty Property, BindingBase Binding)> Calls { get; } = new List<(DependencyObject, DependencyProperty, BindingBase)>();
		public static void SetBinding(DependencyObject target, DependencyProperty dp, BindingBase binding) => Calls.Add((target, dp, binding));
	}
}

namespace Microsoft.UI.Xaml.Media
{
	public class Brush : DependencyObject { protected Brush() { } public double Opacity { get; set; } }
	[Markup.ContentProperty(Name = "Color")]
	public sealed class SolidColorBrush : Brush { public SolidColorBrush() { } public SolidColorBrush(Windows.UI.Color color) { Color = color; } public Windows.UI.Color Color { get; set; } }
	public class ImageSource : DependencyObject { internal ImageSource() { } }
	public class SystemBackdrop : DependencyObject { protected SystemBackdrop() { } }
	public class MicaBackdrop : SystemBackdrop { public MicaBackdrop() { } public Composition.SystemBackdrops.MicaKind Kind { get; set; } }
}

namespace Microsoft.UI.Xaml.Media.Imaging
{
	public class BitmapSource : ImageSource { protected BitmapSource() { } }
	public sealed class BitmapImage : BitmapSource { public BitmapImage() { } public BitmapImage(Uri uriSource) { UriSource = uriSource; } public Uri UriSource { get; set; } }
}

namespace Microsoft.UI.Xaml.Documents
{
	public class TextElement : DependencyObject { internal TextElement() { } }
	public class Inline : TextElement { internal Inline() { } }
	[Markup.ContentProperty(Name = "Text")]
	public sealed class Run : Inline { public Run() { } public string Text { get; set; } }
	public sealed class InlineCollection : IList<Inline>
	{
		readonly List<Inline> _l = new List<Inline>();
		public Inline this[int index] { get => _l[index]; set => _l[index] = value; }
		public int Count => _l.Count;
		public bool IsReadOnly => false;
		public void Add(Inline item) => _l.Add(item);
		public void Clear() => _l.Clear();
		public bool Contains(Inline item) => _l.Contains(item);
		public void CopyTo(Inline[] array, int arrayIndex) => _l.CopyTo(array, arrayIndex);
		public IEnumerator<Inline> GetEnumerator() => _l.GetEnumerator();
		public int IndexOf(Inline item) => _l.IndexOf(item);
		public void Insert(int index, Inline item) => _l.Insert(index, item);
		public bool Remove(Inline item) => _l.Remove(item);
		public void RemoveAt(int index) => _l.RemoveAt(index);
		IEnumerator IEnumerable.GetEnumerator() => _l.GetEnumerator();
	}
}

namespace Microsoft.UI.Xaml.Shapes
{
	public class Shape : FrameworkElement { protected Shape() { } public Brush Fill { get; set; } public Brush Stroke { get; set; } public double StrokeThickness { get; set; } }
	public sealed class Rectangle : Shape { public Rectangle() { } public double RadiusX { get; set; } public double RadiusY { get; set; } }
}

namespace Microsoft.UI.Xaml.Resources
{
	public class CustomXamlResourceLoader
	{
		public CustomXamlResourceLoader() { }
		public static CustomXamlResourceLoader Current { get; set; }
		protected virtual object GetResource(string resourceId, string objectType, string propertyName, string propertyType) => null;
	}
}
