namespace Gtk4.Uwp;

// Parameter type of the placeholder constructor the source mapping leaves where it drops a constructor of a shared type,
// so that the type does not get an implicit public one (the real UWP types have no public constructor there).
internal sealed class DroppedConstructor
{
}
