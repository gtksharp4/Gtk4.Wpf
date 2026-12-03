using Microsoft.UI.Xaml.Controls.Primitives;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A button of a command bar: an icon and a label, shown stacked in the bar and as a menu row in the overflow.
/// Template settings are not implemented.
/// </summary>
public class AppBarButton : Button, ICommandBarElement
{
	public AppBarButton()
	{
		Rebuild();
	}

	public static DependencyProperty LabelProperty { get; } = DependencyProperty.Register(
		nameof(Label), typeof(string), typeof(AppBarButton), new PropertyMetadata(string.Empty));

	public static DependencyProperty IconProperty { get; } = DependencyProperty.Register(
		nameof(Icon), typeof(IconElement), typeof(AppBarButton), new PropertyMetadata(null!));

	public static DependencyProperty LabelPositionProperty { get; } = DependencyProperty.Register(
		nameof(LabelPosition), typeof(CommandBarLabelPosition), typeof(AppBarButton),
		new PropertyMetadata(CommandBarLabelPosition.Default));

	public static DependencyProperty IsCompactProperty { get; } = DependencyProperty.Register(
		nameof(IsCompact), typeof(bool), typeof(AppBarButton), new PropertyMetadata(false));

	public static DependencyProperty IsInOverflowProperty { get; } = DependencyProperty.Register(
		nameof(IsInOverflow), typeof(bool), typeof(AppBarButton), new PropertyMetadata(false));

	public static DependencyProperty DynamicOverflowOrderProperty { get; } = DependencyProperty.Register(
		nameof(DynamicOverflowOrder), typeof(int), typeof(AppBarButton), new PropertyMetadata(0));

	public static DependencyProperty KeyboardAcceleratorTextOverrideProperty { get; } = DependencyProperty.Register(
		nameof(KeyboardAcceleratorTextOverride), typeof(string), typeof(AppBarButton),
		new PropertyMetadata(string.Empty));

	public string Label
	{
		get => (string)GetValue(LabelProperty);
		set => SetValue(LabelProperty, value);
	}

	public IconElement Icon
	{
		get => (IconElement)GetValue(IconProperty);
		set => SetValue(IconProperty, value);
	}

	public CommandBarLabelPosition LabelPosition
	{
		get => (CommandBarLabelPosition)GetValue(LabelPositionProperty);
		set => SetValue(LabelPositionProperty, value);
	}

	public bool IsCompact
	{
		get => (bool)GetValue(IsCompactProperty);
		set => SetValue(IsCompactProperty, value);
	}

	public bool IsInOverflow => (bool)GetValue(IsInOverflowProperty);

	public int DynamicOverflowOrder
	{
		get => (int)GetValue(DynamicOverflowOrderProperty);
		set => SetValue(DynamicOverflowOrderProperty, value);
	}

	public string KeyboardAcceleratorTextOverride
	{
		get => (string)GetValue(KeyboardAcceleratorTextOverrideProperty);
		set => SetValue(KeyboardAcceleratorTextOverrideProperty, value);
	}

	/// <summary>The bar's default label position, set by the bar; Bottom unless it says otherwise.</summary>
	internal CommandBarDefaultLabelPosition BarLabelPosition { get; set; } = CommandBarDefaultLabelPosition.Bottom;

	internal void SetInOverflow(bool value)
	{
		SetValue(IsInOverflowProperty, value);
		Rebuild();
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == LabelProperty || dp == IconProperty || dp == LabelPositionProperty || dp == IsCompactProperty
			|| dp == KeyboardAcceleratorTextOverrideProperty)
			Rebuild();
	}

	/// <summary>Whether the label is drawn: not when the bar or the button collapses it, never in compact mode.</summary>
	internal bool LabelVisible =>
		!IsCompact && Label.Length > 0
		&& (LabelPosition == CommandBarLabelPosition.Default
			? BarLabelPosition != CommandBarDefaultLabelPosition.Collapsed
			: false);

	internal void Rebuild()
	{
		var peer = (WpfC.Button)Peer;
		peer.BorderThickness = new Wpf.Thickness(0);
		peer.Background = System.Windows.Media.Brushes.Transparent;
		var icon = Icon;
		var iconPeer = icon?.Peer;
		if (iconPeer?.Parent is WpfC.Panel old)
			old.Children.Remove(iconPeer);
		if (IsInOverflow)
		{
			var row = MenuRow.NewGrid();
			MenuRow.AddIcon(row, icon);
			MenuRow.AddText(row, Label);
			string accelerator = KeyboardAcceleratorTextOverride;
			if (accelerator.Length == 0)
				foreach (var a in KeyboardAccelerators)
				{
					accelerator = AcceleratorFormat.Format(a);
					break;
				}
			if (accelerator.Length > 0)
			{
				var accel = new WpfC.TextBlock { Text = accelerator, Opacity = 0.7 };
				WpfC.Grid.SetColumn(accel, 2);
				row.Children.Add(accel);
			}
			peer.HorizontalContentAlignment = Wpf.HorizontalAlignment.Stretch;
			peer.Padding = new Wpf.Thickness(8, 7, 8, 7);
			peer.Content = row;
			return;
		}
		bool right = BarLabelPosition == CommandBarDefaultLabelPosition.Right;
		var stack = new WpfC.StackPanel
		{
			Orientation = right ? WpfC.Orientation.Horizontal : WpfC.Orientation.Vertical,
			HorizontalAlignment = Wpf.HorizontalAlignment.Center,
		};
		if (iconPeer != null)
		{
			iconPeer.HorizontalAlignment = Wpf.HorizontalAlignment.Center;
			stack.Children.Add(iconPeer);
		}
		if (LabelVisible)
			stack.Children.Add(new WpfC.TextBlock
			{
				Text = Label,
				FontSize = 12,
				HorizontalAlignment = Wpf.HorizontalAlignment.Center,
				Margin = right ? new Wpf.Thickness(8, 0, 0, 0) : new Wpf.Thickness(0, 2, 0, 0),
			});
		peer.Padding = new Wpf.Thickness(10, 4, 10, 4);
		peer.MinWidth = IsCompact || !LabelVisible ? 40 : 68;
		peer.Content = stack;
	}
}

/// <summary>A divider between the commands of a command bar.</summary>
public class AppBarSeparator : Control, ICommandBarElement
{
	public AppBarSeparator()
	{
		Rebuild();
	}

	public static DependencyProperty IsCompactProperty { get; } = DependencyProperty.Register(
		nameof(IsCompact), typeof(bool), typeof(AppBarSeparator), new PropertyMetadata(false));

	public static DependencyProperty IsInOverflowProperty { get; } = DependencyProperty.Register(
		nameof(IsInOverflow), typeof(bool), typeof(AppBarSeparator), new PropertyMetadata(false));

	public static DependencyProperty DynamicOverflowOrderProperty { get; } = DependencyProperty.Register(
		nameof(DynamicOverflowOrder), typeof(int), typeof(AppBarSeparator), new PropertyMetadata(0));

	public bool IsCompact
	{
		get => (bool)GetValue(IsCompactProperty);
		set => SetValue(IsCompactProperty, value);
	}

	public bool IsInOverflow => (bool)GetValue(IsInOverflowProperty);

	public int DynamicOverflowOrder
	{
		get => (int)GetValue(DynamicOverflowOrderProperty);
		set => SetValue(DynamicOverflowOrderProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.Border
	{
		Background = System.Windows.Media.Brushes.Gray,
		Opacity = 0.5,
	};

	internal void SetInOverflow(bool value)
	{
		SetValue(IsInOverflowProperty, value);
		Rebuild();
	}

	void Rebuild()
	{
		var peer = (WpfC.Border)Peer;
		if (IsInOverflow)
		{
			peer.Width = double.NaN;
			peer.Height = 1;
			peer.Margin = new Wpf.Thickness(0, 4, 0, 4);
			peer.VerticalAlignment = Wpf.VerticalAlignment.Center;
			peer.HorizontalAlignment = Wpf.HorizontalAlignment.Stretch;
		}
		else
		{
			peer.Width = 1;
			peer.Height = 24;
			peer.Margin = new Wpf.Thickness(4, 0, 4, 0);
			peer.VerticalAlignment = Wpf.VerticalAlignment.Center;
			peer.HorizontalAlignment = Wpf.HorizontalAlignment.Center;
		}
	}
}
