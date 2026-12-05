namespace Microsoft.Windows.Storage;

public enum ApplicationDataCreateDisposition
{
	Always = 0,
	Existing = 1,
}

public enum ApplicationDataLocality
{
	Local = 0,
	Temporary = 2,
	LocalCache = 3,
	SharedLocal = 4,
	Machine = 1000,
}
