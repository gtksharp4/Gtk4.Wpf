using System;
using System.Reflection;
using ElementCssStyle = System.Windows.ElementCssStyle;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The peer of a panel whose layout is managed code (RelativePanel, ItemsRepeater): the owner measures and arranges
/// its children with the WinUI contract (<c>Measure</c>, <c>DesiredSize</c>, <c>Arrange</c>), and this peer then
/// allocates each child's GTK widget at the rectangle the owner arranged it in. GTK does not move widgets by the
/// managed arrange, so a custom GTK layout manager does it.
/// </summary>
sealed class HostedPanel : WpfC.Panel
{
	LayoutHostBox? _host;
	ElementCssStyle? _style;
	string _borderCss = string.Empty;

	/// <summary>Measures the children for an available size and returns the desired size of the panel.</summary>
	public Func<Wpf.Size, Wpf.Size>? Measurer { get; set; }

	/// <summary>Arranges the children (<c>UIElement.Arrange</c>) in a final size.</summary>
	public Func<Wpf.Size, Wpf.Size>? Arranger { get; set; }

	/// <summary>
	/// When set, places the child widgets (after the measure and arrange of the allocated size) in place of the
	/// default placement at each child's arranged rectangle; it takes the allocated width and height.
	/// </summary>
	public Action<int, int>? Allocator { get; set; }

	/// <summary>True to report the natural size as the minimum too, as a scrolled child must (GTK scrolls by the minimum).</summary>
	public bool MinimumIsNatural { get; set; }

	/// <summary>Like <see cref="MinimumIsNatural"/> for the horizontal axis only.</summary>
	public bool MinimumIsNaturalHorizontal { get; set; }

	/// <summary>Like <see cref="MinimumIsNatural"/> for the vertical axis only (measured for the allocated width).</summary>
	public bool MinimumIsNaturalVertical { get; set; }

	internal override bool IsWidgetCreated => _host != null;

	protected override Gtk.Widget CreateWidget()
	{
		_host = new LayoutHostBox(this);
		foreach (Wpf.UIElement child in Children)
			_host.Append(child.Widget);
		_style = new ElementCssStyle(_host);
		_style.Update(_borderCss);
		return _host;
	}

	protected override void AddChildWidget(Wpf.UIElement child)
	{
		_host!.Append(child.Widget);
		_host.QueueResize();
	}

	protected override void RemoveChildWidget(Wpf.UIElement child)
	{
		_host!.Remove(child.Widget);
		_host.QueueResize();
	}

	/// <summary>The panel border as CSS (painted, takes no room: the owner reserves the thickness itself).</summary>
	public void SetBorder(string css)
	{
		if (_borderCss == css)
			return;
		_borderCss = css;
		if (_host == null)
			return;
		_style ??= new ElementCssStyle(_host);
		_style.Update(css);
		_host.QueueResize();
	}

	/// <summary>The owner's layout changed: GTK measures and allocates again.</summary>
	public void InvalidateHost()
	{
		InvalidateMeasure();
		_host?.QueueResize();
	}

	protected override Wpf.Size MeasureOverride(Wpf.Size availableSize)
	{
		if (Measurer == null)
			return default;
		using (LayoutScope.Enter())
			return Measurer(availableSize);
	}

	protected override Wpf.Size ArrangeOverride(Wpf.Size finalSize)
	{
		if (Arranger != null)
			using (LayoutScope.Enter())
				Arranger(finalSize);
		return finalSize;
	}

	/// <summary>GTK measure: the natural size is the desired size under the constraint of the other axis.</summary>
	internal void GtkRequest(Gtk.Orientation orientation, int forSize, out int minimum, out int natural)
	{
		bool horizontal = orientation == Gtk.Orientation.Horizontal;
		double width = !horizontal && forSize >= 0 ? forSize : double.PositiveInfinity;
		var desired = MeasureOverride(new Wpf.Size(width, double.PositiveInfinity));
		double content = horizontal ? desired.Width : desired.Height;
		double explicitSize = horizontal ? Width : Height;
		double lo = horizontal ? MinWidth : MinHeight;
		double hi = horizontal ? MaxWidth : MaxHeight;
		double wanted = Math.Max(lo, Math.Min(double.IsNaN(explicitSize) ? content : explicitSize, hi));
		natural = ToRequest(wanted);
		minimum = MinimumIsNatural || (horizontal ? MinimumIsNaturalHorizontal : MinimumIsNaturalVertical) ? natural : 0;
	}

	/// <summary>GTK allocate: lay the children out for the allocated size and place their widgets.</summary>
	internal void GtkAllocate(int width, int height)
	{
		var size = new Wpf.Size(width, height);
		MeasureOverride(size);
		ArrangeOverride(size);
		if (Allocator != null)
		{
			Allocator(width, height);
			return;
		}
		foreach (Wpf.UIElement child in Children)
		{
			if (!child.HasBackingWidget || !child.Widget.Visible)
				continue;
			var rect = ChildPlacement.Widget(child, child.ArrangeRect);
			int w = (int)Math.Round(rect.Width), h = (int)Math.Round(rect.Height);
			var origin = new Graphene.Point().Init((float)rect.X, (float)rect.Y);
			child.Widget.Allocate(w, h, -1, new Gsk.Transform().Translate(origin));
		}
	}

	static int ToRequest(double value) =>
		double.IsNaN(value) || value <= 0 ? 0 : (int)Math.Min(Math.Ceiling(value - 1e-6), 100000);
}

/// <summary>Where a child's widget goes inside the slot its owner arranged it in.</summary>
static class ChildPlacement
{
	/// <summary>
	/// The widget rectangle of <paramref name="child"/> in <paramref name="slot"/>: the slot less the margin, then the
	/// explicit size or natural size of the widget (never below its minimum) placed by the alignment.
	/// </summary>
	public static Wpf.Rect Widget(Wpf.UIElement child, Wpf.Rect slot)
	{
		// The widget carries the margin as GTK margins (see FrameworkElement.GtkMargin), so its measured size and its
		// allocation include them and the slot is allocated as it is.
		var fe = child as Wpf.FrameworkElement;
		var gm = fe?.GtkMargin ?? default;
		double marginW = gm.Left + gm.Right, marginH = gm.Top + gm.Bottom;
		var widget = child.Widget;
		widget.Measure(Gtk.Orientation.Horizontal, -1, out int minW, out int natW, out _, out _);
		double width = Extent(fe?.HorizontalAlignment == Wpf.HorizontalAlignment.Stretch || fe == null, fe?.Width,
			fe?.MinWidth, fe?.MaxWidth, slot.Width, marginW, natW, minW);
		widget.Measure(Gtk.Orientation.Vertical, (int)Math.Round(width), out int minH, out int natH, out _, out _);
		double height = Extent(fe?.VerticalAlignment == Wpf.VerticalAlignment.Stretch || fe == null, fe?.Height,
			fe?.MinHeight, fe?.MaxHeight, slot.Height, marginH, natH, minH);
		double x = slot.X, y = slot.Y;
		double slackW = slot.Width - width, slackH = slot.Height - height;
		switch (fe?.HorizontalAlignment)
		{
			case Wpf.HorizontalAlignment.Right: x += slackW; break;
			case Wpf.HorizontalAlignment.Center:
			case Wpf.HorizontalAlignment.Stretch: x += slackW / 2; break;
		}
		switch (fe?.VerticalAlignment)
		{
			case Wpf.VerticalAlignment.Bottom: y += slackH; break;
			case Wpf.VerticalAlignment.Center:
			case Wpf.VerticalAlignment.Stretch: y += slackH / 2; break;
		}
		return new Wpf.Rect(x, y, width, height);
	}

	static double Extent(bool stretch, double? explicitSize, double? min, double? max, double slot, double margin,
		int natural, int minimum)
	{
		double size = explicitSize is { } e && !double.IsNaN(e)
			? Math.Max(min ?? 0, Math.Min(e, max ?? double.PositiveInfinity)) + margin
			: stretch ? slot : Math.Min(natural, slot);
		return Math.Max(size, minimum);
	}
}

/// <summary>Marks the span in which a managed layout runs, so that <c>UIElement.DesiredSize</c> reports GTK sizes.</summary>
static class LayoutScope
{
	[ThreadStatic]
	static int _depth;

	public static bool Active => _depth > 0;

	public static Scope Enter()
	{
		_depth++;
		return default;
	}

	public readonly struct Scope : IDisposable
	{
		public void Dispose() => _depth--;
	}
}

sealed class LayoutHostBox : Gtk.Box, global::System.Windows.Media.IBackdrop
{
	readonly HostedPanel _owner;

	internal LayoutHostBox(HostedPanel owner) : base(Gtk.Orientation.Horizontal, 0)
	{
		_owner = owner;
		Name = "GtkBackdropBox";
		var layout = HostLayoutCallbacks.Create();
		if (layout != null)
			LayoutManager = layout;
	}

	protected override void OnSnapshot(Gtk.Snapshot snapshot) =>
		global::System.Windows.Media.BrushPaint.Snapshot(this, snapshot, base.OnSnapshot);

	internal void Request(Gtk.Orientation orientation, int forSize, out int minimum, out int natural) =>
		_owner.GtkRequest(orientation, forSize, out minimum, out natural);

	internal void Place(int width, int height) => _owner.GtkAllocate(width, height);
}

/// <summary>
/// Process-lifetime callbacks of a <see cref="Gtk.CustomLayout"/>, created through GtkSharp's native binding (the
/// technique of the WPF Grid): GtkSharp releases its native delegate wrappers after the first call, so they are rooted
/// here. Null when that shape changes, which keeps the Box layout.
/// </summary>
static class HostLayoutCallbacks
{
	static readonly object[] _roots = new object[3];
	static readonly Delegate? _create;
	static readonly object[]? _natives;

	static HostLayoutCallbacks()
	{
		try
		{
			var asm = typeof(Gtk.CustomLayout).Assembly;
			const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
				| BindingFlags.NonPublic;
			_create = (Delegate?)typeof(Gtk.CustomLayout).GetField("gtk_custom_layout_new", all)?.GetValue(null);
			Gtk.CustomRequestModeFunc mode = _ => Gtk.SizeRequestMode.HeightForWidth;
			Gtk.CustomMeasureFunc measure = Measure;
			Gtk.CustomAllocateFunc allocate = Allocate;
			var managed = new Delegate[] { mode, measure, allocate };
			var names = new[] { "CustomRequestModeFuncWrapper", "CustomMeasureFuncWrapper", "CustomAllocateFuncWrapper" };
			var natives = new object[3];
			for (int i = 0; i < 3; i++)
			{
				var type = asm.GetType("GtkSharp." + names[i], throwOnError: true)!;
				_roots[i] = Activator.CreateInstance(type, all, null, new object[] { managed[i] }, null)!;
				natives[i] = type.GetField("NativeDelegate", all)!.GetValue(_roots[i])!;
			}
			_natives = natives;
		}
		catch (Exception ex) when (ex is ArgumentException or MissingMemberException or TypeLoadException
			or InvalidOperationException or TargetInvocationException)
		{
			_create = null;
			_natives = null;
		}
	}

	internal static Gtk.CustomLayout? Create()
	{
		if (_create == null || _natives == null)
			return null;
		var raw = (IntPtr)_create.DynamicInvoke(_natives)!;
		return raw == IntPtr.Zero ? null : new Gtk.CustomLayout(raw);
	}

	static void Measure(Gtk.Widget widget, Gtk.Orientation orientation, int forSize,
		out int minimum, out int natural, out int minimumBaseline, out int naturalBaseline)
	{
		minimum = natural = 0;
		minimumBaseline = naturalBaseline = -1;
		if (widget is LayoutHostBox host)
			host.Request(orientation, forSize, out minimum, out natural);
		else
			ControlLayoutHost.Of(widget)?.Request(orientation, forSize, out minimum, out natural);
	}

	static void Allocate(Gtk.Widget widget, int width, int height, int baseline)
	{
		if (widget is LayoutHostBox host)
			host.Place(width, height);
		else
			ControlLayoutHost.Of(widget)?.Place(width, height);
	}
}
