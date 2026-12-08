namespace Microsoft.UI.Xaml.Controls
{
	using DependencyObject = global::Windows.UI.Xaml.DependencyObject;
	using DependencyProperty = global::Windows.UI.Xaml.DependencyProperty;
	using PropertyMetadata = global::Windows.UI.Xaml.PropertyMetadata;
	using SolidColorBrush = global::Windows.UI.Xaml.Media.SolidColorBrush;
	using WinControl = global::Windows.UI.Xaml.Controls.Control;

	/// <summary>
	/// Asks for the system backdrop material behind a root or page. GTK has no translucent window material, so the
	/// fallback is the opaque Mica base colour of the active theme (<c>SolidBackgroundFillColorBase</c>, what WinUI 2
	/// itself falls back to when Mica is off), applied to <c>Background</c> when the page has none, and re-applied when
	/// the theme changes. A background the app sets itself is left alone.
	/// </summary>
	public sealed class BackdropMaterial : DependencyObject
	{
		internal BackdropMaterial()
		{
		}

		public static DependencyProperty ApplyToRootOrPageBackgroundProperty { get; } = DependencyProperty.RegisterAttached(
			"ApplyToRootOrPageBackground", typeof(bool), typeof(BackdropMaterial), new PropertyMetadata(false, Changed));

		static readonly DependencyProperty FallbackBrushProperty = DependencyProperty.RegisterAttached(
			"FallbackBrush", typeof(SolidColorBrush), typeof(BackdropMaterial), new PropertyMetadata(null!));

		public static bool GetApplyToRootOrPageBackground(WinControl element) =>
			(bool)element.GetValue(ApplyToRootOrPageBackgroundProperty);

		public static void SetApplyToRootOrPageBackground(WinControl element, bool value) =>
			element.SetValue(ApplyToRootOrPageBackgroundProperty, value);

		static void Changed(DependencyObject d, global::Windows.UI.Xaml.DependencyPropertyChangedEventArgs e)
		{
			if (d is not WinControl control)
				return;
			if ((bool)e.NewValue)
			{
				control.ActualThemeChanged += OnThemeChanged;
				Apply(control);
			}
			else
			{
				control.ActualThemeChanged -= OnThemeChanged;
				if (control.GetValue(FallbackBrushProperty) is { } ours && ReferenceEquals(control.Background, ours))
					control.Background = null!;
				control.SetValue(FallbackBrushProperty, null!);
			}
		}

		static void OnThemeChanged(global::Windows.UI.Xaml.FrameworkElement sender, object args)
		{
			if (sender is WinControl control)
				Apply(control);
		}

		static void Apply(WinControl control)
		{
			var ours = control.GetValue(FallbackBrushProperty);
			if (control.Background != null && !ReferenceEquals(control.Background, ours))
				return;
			if (global::Windows.UI.Xaml.FluentControlResources.Resolve("SolidBackgroundFillColorBaseBrush", control)
				is SolidColorBrush brush)
			{
				var fallback = new SolidColorBrush(brush.Color);
				control.SetValue(FallbackBrushProperty, fallback);
				control.Background = fallback;
			}
		}
	}
}
