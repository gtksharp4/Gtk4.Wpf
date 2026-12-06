namespace Microsoft.UI.Xaml.Media;

public partial class Projection
{
	/// <summary>The CSS functions of the 2D map (a, b, c, d, tx, ty), for a renderer that skips 3D nodes.</summary>
	internal static string Flat(double a, double b, double c, double d, double tx, double ty) =>
		global::System.Windows.Media.AffineCss.Functions(a, b, c, d, tx, ty);
}
