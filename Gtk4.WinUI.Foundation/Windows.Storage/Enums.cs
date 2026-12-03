using System;

namespace Windows.Storage;

public enum FileAccessMode
{
	Read = 0,
	ReadWrite = 1,
}

public enum CreationCollisionOption
{
	GenerateUniqueName = 0,
	ReplaceExisting = 1,
	FailIfExists = 2,
	OpenIfExists = 3,
}

public enum NameCollisionOption
{
	GenerateUniqueName = 0,
	ReplaceExisting = 1,
	FailIfExists = 2,
}

public enum StorageDeleteOption
{
	Default = 0,
	PermanentDelete = 1,
}

[Flags]
public enum StorageItemTypes : uint
{
	None = 0,
	File = 1,
	Folder = 2,
}

[Flags]
public enum FileAttributes : uint
{
	Normal = 0,
	ReadOnly = 1,
	Directory = 16,
	Archive = 32,
	Temporary = 256,
	LocallyIncomplete = 512,
}

public enum ApplicationDataLocality
{
	Local = 0,
	Roaming = 1,
	Temporary = 2,
	LocalCache = 3,
	SharedLocal = 4,
}

public enum ApplicationDataCreateDisposition
{
	Always = 0,
	Existing = 1,
}
