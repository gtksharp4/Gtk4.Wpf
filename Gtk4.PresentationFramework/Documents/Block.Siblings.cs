namespace System.Windows.Documents;

public abstract partial class Block
{
	/// <summary>The blocks of the parent that hold this block, or null when it has no block container.</summary>
	public BlockCollection? SiblingBlocks => Parent switch
	{
		FlowDocument d => d.Blocks,
		Section s => s.Blocks,
		ListItem i => i.Blocks,
		TableCell c => c.Blocks,
		AnchoredBlock a => a.Blocks,
		_ => null,
	};
}
