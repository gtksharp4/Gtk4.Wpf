using System;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.UI.Core;
using Windows.UI.StartScreen;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public sealed class JumpListAndMemoryTests : IDisposable
{
	public void Dispose() => JumpList.Reset();

	[Fact]
	public void The_jump_list_is_not_supported_but_keeps_what_was_saved_in_the_process()
	{
		Assert.False(JumpList.IsSupported());
		JumpList.Reset();
	}

	[Fact]
	public async Task SaveAsync_then_LoadCurrentAsync_returns_copies_of_the_items()
	{
		var list = await JumpList.LoadCurrentAsync();
		Assert.Empty(list.Items);
		var item = JumpListItem.CreateWithArguments("--new", "New window");
		item.Description = "Opens a window";
		item.GroupName = "Tasks";
		item.Logo = new Uri("ms-appx:///Assets/new.png");
		list.Items.Add(item);
		list.Items.Add(JumpListItem.CreateSeparator());
		list.SystemGroupKind = JumpListSystemGroupKind.Recent;
		await list.SaveAsync();

		item.DisplayName = "Changed after saving";
		var loaded = await JumpList.LoadCurrentAsync();
		Assert.Equal(2, loaded.Items.Count);
		Assert.Equal(JumpListSystemGroupKind.Recent, loaded.SystemGroupKind);
		var first = loaded.Items[0];
		Assert.Equal(JumpListItemKind.Arguments, first.Kind);
		Assert.Equal("--new", first.Arguments);
		Assert.Equal("New window", first.DisplayName);
		Assert.Equal("Opens a window", first.Description);
		Assert.Equal("Tasks", first.GroupName);
		Assert.Equal(new Uri("ms-appx:///Assets/new.png"), first.Logo);
		Assert.False(first.RemovedByUser);
		Assert.Equal(JumpListItemKind.Separator, loaded.Items[1].Kind);
		Assert.NotSame(first, list.Items[0]);
	}

	[Fact]
	public void A_jump_list_item_needs_arguments_and_a_name()
	{
		Assert.Throws<ArgumentNullException>(() => JumpListItem.CreateWithArguments(null!, "x"));
		Assert.Throws<ArgumentNullException>(() => JumpListItem.CreateWithArguments("a", null!));
		Assert.Equal(string.Empty, JumpListItem.CreateSeparator().DisplayName);
	}

	[Fact]
	public void MemoryBuffer_references_share_the_bytes_and_close_with_the_buffer()
	{
		var buffer = new MemoryBuffer(16);
		var one = buffer.CreateReference();
		var two = buffer.CreateReference();
		Assert.Equal(16u, one.Capacity);
		MemoryBuffer.GetBytes(one)[3] = 42;
		Assert.Equal(42, MemoryBuffer.GetBytes(two)[3]);

		int closed = 0;
		one.Closed += (sender, args) => closed++;
		two.Closed += (sender, args) => closed++;
		one.Dispose();
		Assert.Equal(1, closed);
		Assert.Throws<ObjectDisposedException>(() => one.Capacity);
		buffer.Dispose();
		Assert.Equal(2, closed);
		Assert.Throws<ObjectDisposedException>(() => buffer.CreateReference());
		buffer.Dispose();
		Assert.Equal(2, closed);
	}

	[Fact]
	public void CoreInputDeviceTypes_combine_as_flags_with_the_real_values()
	{
		Assert.Equal(1u, (uint)CoreInputDeviceTypes.Touch);
		Assert.Equal(2u, (uint)CoreInputDeviceTypes.Pen);
		Assert.Equal(4u, (uint)CoreInputDeviceTypes.Mouse);
		var all = CoreInputDeviceTypes.Touch | CoreInputDeviceTypes.Pen | CoreInputDeviceTypes.Mouse;
		Assert.Equal(7u, (uint)all);
		Assert.True(all.HasFlag(CoreInputDeviceTypes.Pen));
	}
}
