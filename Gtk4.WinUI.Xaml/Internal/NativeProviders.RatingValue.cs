using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Automation;

static partial class NativeProviders
{
	/// <summary>
	/// Value of a rating control as the string of WinUI's <c>RatingControlAutomationPeer</c>: "Rating, 3 of 5" (the
	/// en-US resources; "Community Rating, ..." for the placeholder, "Rating Unset" for none). The fewest fraction
	/// digits that keep two decimals are shown. <c>SetValue</c> parses a number in the current culture.
	/// </summary>
	public sealed class RatingValue : IValueProvider
	{
		readonly RatingControl _rating;

		public RatingValue(RatingControl rating) => _rating = rating;

		public bool IsReadOnly => _rating.IsReadOnly;

		public string Value
		{
			get
			{
				if (_rating.Value != -1)
					return Format("Rating, {0} of {1}", _rating.Value);
				return _rating.PlaceholderValue == -1
					? "Rating Unset" : Format("Community Rating, {0} of {1}", _rating.PlaceholderValue);
			}
		}

		string Format(string pattern, double value)
		{
			int hundredths = (int)(value * 100);
			int digits = hundredths % 100 == 0 ? 0 : hundredths % 10 == 0 ? 1 : 2;
			return string.Format(pattern, value.ToString("F" + digits, global::System.Globalization.CultureInfo.CurrentCulture),
				_rating.MaxRating.ToString(global::System.Globalization.CultureInfo.CurrentCulture));
		}

		/// <summary>An unparsable string changes nothing, as in WinUI.</summary>
		public void SetValue(string value)
		{
			RequireEnabled(_rating);
			if (_rating.IsReadOnly)
				throw new global::System.InvalidOperationException("The rating is read only.");
			if (double.TryParse(value, global::System.Globalization.NumberStyles.Float,
				global::System.Globalization.CultureInfo.CurrentCulture, out var parsed))
				_rating.Value = parsed;
		}
	}
}
