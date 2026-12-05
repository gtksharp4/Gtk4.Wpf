using System.Collections.Generic;

namespace Windows.ApplicationModel.Resources;

static partial class ResourceStore
{
	/// <summary>All entries of a map (names with dots, as stored in the <c>.resw</c> file); null when there is no file.</summary>
	public static IReadOnlyDictionary<string, string>? Entries(string map) =>
		Load(string.IsNullOrEmpty(map) ? DefaultMap : map);
}
