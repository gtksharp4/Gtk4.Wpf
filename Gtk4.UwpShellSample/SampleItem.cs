using System.Collections.ObjectModel;

namespace ShellApp
{
	public sealed class SampleItem
	{
		public int Id { get; set; }

		public string Title { get; set; }

		public string Description { get; set; }

		public override string ToString() => Title;

		public static ObservableCollection<SampleItem> CreateAll()
		{
			var items = new ObservableCollection<SampleItem>();
			string[] titles = { "Alpha", "Bravo", "Charlie", "Delta", "Echo" };
			for (int i = 0; i < titles.Length; i++)
			{
				items.Add(new SampleItem
				{
					Id = i + 1,
					Title = titles[i],
					Description = "Details of item " + titles[i] + " (number " + (i + 1) + ").",
				});
			}
			return items;
		}
	}
}
