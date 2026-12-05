namespace Windows.Graphics.Printing.OptionDetails;

public enum PrintOptionStates
{
	None = 0,
	Enabled = 1,
	Constrained = 2,
}

public enum PrintOptionType
{
	Unknown = 0,
	Number = 1,
	Text = 2,
	ItemList = 3,
	Toggle = 4,
}
