using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Windows.Foundation.Collections;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>DispatcherTimer, TextReadingOrder and DependencyObjectCollection.</summary>
public class CoreTypesTests
{
	sealed class Item : DependencyObject
	{
	}

	[Fact]
	public void The_enums_carry_the_real_values()
	{
		Assert.Equal(TextReadingOrder.Default, TextReadingOrder.UseFlowDirection);
		Assert.Equal(1, (int)TextReadingOrder.DetectFromContent);
	}

	[Fact]
	public void DependencyObjectCollection_raises_VectorChanged_for_each_change()
	{
		var collection = new DependencyObjectCollection();
		var log = new List<(CollectionChange, uint)>();
		collection.VectorChanged += (s, e) =>
		{
			Assert.Same(collection, s);
			log.Add((e.CollectionChange, e.Index));
		};
		var a = new Item();
		var b = new Item();
		var c = new Item();
		collection.Add(a);
		collection.Insert(0, b);
		collection[1] = c;
		Assert.True(collection.Remove(b));
		Assert.False(collection.Remove(b));
		collection.RemoveAt(0);
		collection.Clear();
		Assert.Equal(new[]
		{
			(CollectionChange.ItemInserted, 0u), (CollectionChange.ItemInserted, 0u),
			(CollectionChange.ItemChanged, 1u), (CollectionChange.ItemRemoved, 0u),
			(CollectionChange.ItemRemoved, 0u), (CollectionChange.Reset, 0u),
		}, log);
		Assert.Empty(collection);
	}

	[Fact]
	public void DependencyObjectCollection_is_a_list_that_refuses_null()
	{
		var collection = new DependencyObjectCollection();
		var a = new Item();
		collection.Add(a);
		Assert.Equal(1, collection.Count);
		Assert.Equal(0, collection.IndexOf(a));
		Assert.True(collection.Contains(a));
		Assert.Same(a, collection[0]);
		var copy = new DependencyObject[1];
		collection.CopyTo(copy, 0);
		Assert.Same(a, copy[0]);
		Assert.Throws<ArgumentNullException>(() => collection.Add(null!));
		Assert.False(collection.IsReadOnly);
	}
}
