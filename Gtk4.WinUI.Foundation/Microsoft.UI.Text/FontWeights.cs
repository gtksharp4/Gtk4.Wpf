using Windows.UI.Text;

namespace Microsoft.UI.Text;

public static class FontWeights
{
	public static FontWeight Black { get; } = new FontWeight(900);

	public static FontWeight Bold { get; } = new FontWeight(700);

	public static FontWeight ExtraBlack { get; } = new FontWeight(950);

	public static FontWeight ExtraBold { get; } = new FontWeight(800);

	public static FontWeight ExtraLight { get; } = new FontWeight(200);

	public static FontWeight Light { get; } = new FontWeight(300);

	public static FontWeight Medium { get; } = new FontWeight(500);

	public static FontWeight Normal { get; } = new FontWeight(400);

	public static FontWeight SemiBold { get; } = new FontWeight(600);

	public static FontWeight SemiLight { get; } = new FontWeight(350);

	public static FontWeight Thin { get; } = new FontWeight(100);
}
