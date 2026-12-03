// The default style and control template of the ProgressBar, in the shape of the WinUI 2.7.0 generic.xaml
// (Microsoft.WindowsAppSDK.WinUI, MIT, Copyright (c) Microsoft Corporation): a 1 px track and a 3 px rounded indicator
// (the parts ProgressBarTrack, DeterminateProgressBarIndicator and IndeterminateProgressBarIndicator), brushes from the
// style (Foreground the accent, Background the strong stroke).
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;

namespace Microsoft.UI.Xaml;

static partial class FluentButtonsStyles
{
	static Style ProgressBarStyle()
	{
		var template = GtkTemplateRuntime.CreateControlTemplate(typeof(ProgressBar), owner =>
		{
			var root = new Grid { Name = "LayoutRoot" };
			var track = new Border
			{
				Name = "ProgressBarTrack", Height = 1, CornerRadius = new CornerRadius(0.5),
				VerticalAlignment = VerticalAlignment.Center,
			};
			Bind(track, Border.BackgroundProperty, "Background");
			var determinate = new Border
			{
				Name = "DeterminateProgressBarIndicator", Height = 3, CornerRadius = new CornerRadius(1.5), Width = 0,
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
			};
			Bind(determinate, Border.BackgroundProperty, "Foreground");
			var indeterminate = new Border
			{
				Name = "IndeterminateProgressBarIndicator", Height = 3, CornerRadius = new CornerRadius(1.5),
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
				Visibility = Visibility.Collapsed,
			};
			Bind(indeterminate, Border.BackgroundProperty, "Foreground");
			root.Children.Add(track);
			root.Children.Add(determinate);
			root.Children.Add(indeterminate);
			return root;
		});
		return MakeStyle(typeof(ProgressBar), new[]
		{
			"Foreground|@AccentFillColorDefaultBrush",
			"Background|@ControlStrongStrokeColorDefaultBrush",
			"MinHeight|3",
		}, template);
	}
}
