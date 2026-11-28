using System.Collections.Generic;
using System.Windows.Controls;
using System.Windows.Documents;

namespace System.Windows.Media;

public static partial class VisualTreeHelper
{
	/// <summary>
	/// The content of <paramref name="reference"/> itself (not of its children) as a drawing, or null when it has
	/// none. A <see cref="DrawingVisual"/> yields its recorded commands, a <see cref="Glyphs"/> element and a
	/// <see cref="TextBlock"/> yield one <see cref="GlyphRunDrawing"/> each.
	/// </summary>
	/// <remarks>
	/// Gap: other elements paint through GTK widgets, so they have no drawing; a TextBlock is one unwrapped run on its
	/// first line, without its padding.
	/// </remarks>
	/// <exception cref="ArgumentNullException"><paramref name="reference"/> is null.</exception>
	public static DrawingGroup? GetDrawing(Visual reference)
	{
		if (reference == null) throw new ArgumentNullException(nameof(reference));
		var group = new DrawingGroup();
		switch (reference)
		{
			case DrawingVisual { Drawing: { } context }:
				foreach (var command in context.Commands)
					AddCommand(group.Children, command);
				break;
			case Glyphs glyphs:
				var run = glyphs.ToGlyphRun();
				if (run != null)
					group.Children.Add(new GlyphRunDrawing(glyphs.Fill ?? Brushes.Black, run));
				break;
			case TextBlock { Text.Length: > 0 } block:
				var typeface = new Typeface(block.FontFamily, block.FontStyle, block.FontWeight, block.FontStretch);
				var textRun = GlyphRun.FromText(block.Text, typeface, block.FontSize, new Point(0, 0));
				if (textRun != null)
					group.Children.Add(new GlyphRunDrawing(block.Foreground ?? Brushes.Black, textRun));
				break;
		}
		return group.Children.Count == 0 ? null : group;
	}

	static void AddCommand(ICollection<Drawing> drawings, DrawingContext.DrawCommand command)
	{
		switch (command.Kind)
		{
			case DrawingContext.DrawCommandKind.DrawRectangle when command.Arg is Rect rect:
				drawings.Add(new GeometryDrawing(command.Brush, command.Pen, new RectangleGeometry(rect)));
				break;
			case DrawingContext.DrawCommandKind.DrawEllipse
				when command.Arg is ValueTuple<Point, double, double> e:
				drawings.Add(new GeometryDrawing(command.Brush, command.Pen,
					new EllipseGeometry(e.Item1, e.Item2, e.Item3)));
				break;
			case DrawingContext.DrawCommandKind.DrawLine when command.Arg is ValueTuple<Point, Point> line:
				drawings.Add(new GeometryDrawing(null, command.Pen, new LineGeometry(line.Item1, line.Item2)));
				break;
			case DrawingContext.DrawCommandKind.DrawGeometry when command.Arg is Geometry geometry:
				drawings.Add(new GeometryDrawing(command.Brush, command.Pen, geometry));
				break;
			case DrawingContext.DrawCommandKind.DrawText when command.Arg is ValueTuple<FormattedText, Point> t:
				var run = GlyphRun.FromText(t.Item1.Text, t.Item1.Typeface, t.Item1.FontSize, t.Item2);
				if (run != null)
					drawings.Add(new GlyphRunDrawing(t.Item1.Foreground ?? Brushes.Black, run));
				break;
		}
	}
}
