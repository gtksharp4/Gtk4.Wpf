using System;
using System.Linq;
using Windows.ApplicationModel.Contacts;
using Windows.ApplicationModel.DataTransfer;
using Windows.Devices.Geolocation;
using Windows.Globalization.NumberFormatting;
using WinRT;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>Number rounders, the HTML clipboard format, Geopoint, Contact and the WinRT cast helper.</summary>
public sealed class GlobalizationAndTypesTests
{
	// ---- rounders ----

	static double Round(RoundingAlgorithm algorithm, double increment, double value) =>
		new IncrementNumberRounder { RoundingAlgorithm = algorithm, Increment = increment }.RoundDouble(value);

	[Theory]
	// value 2.5 and -2.5 with increment 1: the halfway cases that tell the algorithms apart
	[InlineData(RoundingAlgorithm.RoundDown, 2.5, 2)]
	[InlineData(RoundingAlgorithm.RoundDown, -2.5, -3)]
	[InlineData(RoundingAlgorithm.RoundUp, 2.5, 3)]
	[InlineData(RoundingAlgorithm.RoundUp, -2.5, -2)]
	[InlineData(RoundingAlgorithm.RoundTowardsZero, 2.5, 2)]
	[InlineData(RoundingAlgorithm.RoundTowardsZero, -2.5, -2)]
	[InlineData(RoundingAlgorithm.RoundAwayFromZero, 2.5, 3)]
	[InlineData(RoundingAlgorithm.RoundAwayFromZero, -2.5, -3)]
	[InlineData(RoundingAlgorithm.RoundHalfDown, 2.5, 2)]
	[InlineData(RoundingAlgorithm.RoundHalfDown, -2.5, -3)]
	[InlineData(RoundingAlgorithm.RoundHalfUp, 2.5, 3)]
	[InlineData(RoundingAlgorithm.RoundHalfUp, -2.5, -2)]
	[InlineData(RoundingAlgorithm.RoundHalfTowardsZero, 2.5, 2)]
	[InlineData(RoundingAlgorithm.RoundHalfTowardsZero, -2.5, -2)]
	[InlineData(RoundingAlgorithm.RoundHalfAwayFromZero, 2.5, 3)]
	[InlineData(RoundingAlgorithm.RoundHalfAwayFromZero, -2.5, -3)]
	[InlineData(RoundingAlgorithm.RoundHalfToEven, 2.5, 2)]
	[InlineData(RoundingAlgorithm.RoundHalfToEven, 3.5, 4)]
	[InlineData(RoundingAlgorithm.RoundHalfToEven, -2.5, -2)]
	[InlineData(RoundingAlgorithm.RoundHalfToOdd, 2.5, 3)]
	[InlineData(RoundingAlgorithm.RoundHalfToOdd, 3.5, 3)]
	[InlineData(RoundingAlgorithm.RoundHalfToOdd, -2.5, -3)]
	[InlineData(RoundingAlgorithm.None, 2.5, 2.5)]
	public void Each_algorithm_rounds_a_halfway_value_its_own_way(RoundingAlgorithm algorithm, double value, double expected) =>
		Assert.Equal(expected, Round(algorithm, 1, value));

	[Theory]
	// not halfway: every Half algorithm takes the nearer integer, the directed ones go their way
	[InlineData(RoundingAlgorithm.RoundHalfDown, 2.4, 2)]
	[InlineData(RoundingAlgorithm.RoundHalfDown, 2.6, 3)]
	[InlineData(RoundingAlgorithm.RoundHalfUp, -2.4, -2)]
	[InlineData(RoundingAlgorithm.RoundHalfUp, -2.6, -3)]
	[InlineData(RoundingAlgorithm.RoundHalfToEven, 3.2, 3)]
	[InlineData(RoundingAlgorithm.RoundHalfToOdd, 2.7, 3)]
	[InlineData(RoundingAlgorithm.RoundDown, 2.9, 2)]
	[InlineData(RoundingAlgorithm.RoundDown, -2.1, -3)]
	[InlineData(RoundingAlgorithm.RoundUp, 2.1, 3)]
	[InlineData(RoundingAlgorithm.RoundUp, -2.9, -2)]
	[InlineData(RoundingAlgorithm.RoundTowardsZero, -2.9, -2)]
	[InlineData(RoundingAlgorithm.RoundAwayFromZero, -2.1, -3)]
	[InlineData(RoundingAlgorithm.RoundAwayFromZero, 2.0, 2)]
	public void Values_that_are_not_halfway_go_to_the_nearer_or_the_directed_neighbour(
		RoundingAlgorithm algorithm, double value, double expected) =>
		Assert.Equal(expected, Round(algorithm, 1, value));

	[Theory]
	[InlineData(0.05, 1.234, 1.25)]
	[InlineData(0.05, 1.226, 1.25)]
	[InlineData(0.05, 1.224, 1.2)]
	[InlineData(0.25, 0.37, 0.25)]
	[InlineData(0.25, 0.38, 0.5)]
	[InlineData(5, 12, 10)]
	[InlineData(5, 13, 15)]
	[InlineData(10, 125, 130)]
	[InlineData(0.1, 0.15, 0.2)]
	public void The_increment_sets_the_multiples_values_are_rounded_to(double increment, double value, double expected) =>
		Assert.Equal(expected, Round(RoundingAlgorithm.RoundHalfUp, increment, value), 12);

	[Fact]
	public void The_decimal_arithmetic_makes_binary_ties_exact()
	{
		// 0.15 and 0.35 are not exactly representable; as decimals they are halfway between multiples of 0.1.
		Assert.Equal(0.1, Round(RoundingAlgorithm.RoundHalfDown, 0.1, 0.15), 12);
		Assert.Equal(0.2, Round(RoundingAlgorithm.RoundHalfUp, 0.1, 0.15), 12);
		Assert.Equal(0.4, Round(RoundingAlgorithm.RoundHalfToEven, 0.1, 0.35), 12);
		Assert.Equal(0.3, Round(RoundingAlgorithm.RoundHalfToOdd, 0.1, 0.35), 12);
	}

	[Fact]
	public void The_defaults_are_increment_one_and_half_up_and_odd_inputs_pass_through()
	{
		var rounder = new IncrementNumberRounder();
		Assert.Equal(1.0, rounder.Increment);
		Assert.Equal(RoundingAlgorithm.RoundHalfUp, rounder.RoundingAlgorithm);
		Assert.Equal(3.0, rounder.RoundDouble(2.5));
		rounder.Increment = 0;
		Assert.Equal(2.5, rounder.RoundDouble(2.5));
		rounder.Increment = -1;
		Assert.Equal(2.5, rounder.RoundDouble(2.5));
		rounder.Increment = 1;
		Assert.True(double.IsNaN(rounder.RoundDouble(double.NaN)));
		Assert.True(double.IsPositiveInfinity(rounder.RoundDouble(double.PositiveInfinity)));
	}

	[Fact]
	public void The_integer_and_single_entry_points_round_with_the_same_rules()
	{
		var rounder = new IncrementNumberRounder { Increment = 10, RoundingAlgorithm = RoundingAlgorithm.RoundHalfToEven };
		Assert.Equal(20, rounder.RoundInt32(15));
		Assert.Equal(20, rounder.RoundInt32(25));
		Assert.Equal(-20, rounder.RoundInt32(-15));
		Assert.Equal(40L, rounder.RoundInt64(35));
		Assert.Equal(20u, rounder.RoundUInt32(24));
		Assert.Equal(30ul, rounder.RoundUInt64(26));
		Assert.Equal(20f, rounder.RoundSingle(15f));
		Assert.Equal(int.MaxValue, new IncrementNumberRounder { Increment = 1e9, RoundingAlgorithm = RoundingAlgorithm.RoundUp }
			.RoundInt32(int.MaxValue - 1));
		Assert.Equal(0ul, new IncrementNumberRounder { RoundingAlgorithm = RoundingAlgorithm.RoundDown }.RoundUInt64(0));
	}

	[Fact]
	public void The_significant_digits_rounder_keeps_the_leading_digits()
	{
		var rounder = new SignificantDigitsNumberRounder { SignificantDigits = 3, RoundingAlgorithm = RoundingAlgorithm.RoundHalfUp };
		Assert.Equal(123000.0, rounder.RoundDouble(123456), 6);
		Assert.Equal(1.23, rounder.RoundDouble(1.2345), 9);
		Assert.Equal(0.00123, rounder.RoundDouble(0.0012345), 12);
		Assert.Equal(-1.24, rounder.RoundDouble(-1.2351), 9);
		Assert.Equal(123000L, rounder.RoundInt64(123456));
		Assert.Equal(12ul, rounder.RoundUInt64(12));
		Assert.Equal(0.0, rounder.RoundDouble(0.0));
		rounder.SignificantDigits = 0;
		Assert.Equal(123456.0, rounder.RoundDouble(123456));
		rounder.SignificantDigits = 2;
		rounder.RoundingAlgorithm = RoundingAlgorithm.RoundDown;
		Assert.Equal(120000.0, rounder.RoundDouble(129999), 6);
	}

	[Fact]
	public void A_DecimalFormatter_applies_its_NumberRounder_before_it_formats()
	{
		var formatter = new DecimalFormatter(new[] { "en-US" }, "US");
		Assert.Null(formatter.NumberRounder);
		Assert.Equal("1.2345", formatter.Format(1.2345));
		formatter.NumberRounder = new IncrementNumberRounder { Increment = 0.05, RoundingAlgorithm = RoundingAlgorithm.RoundHalfUp };
		formatter.FractionDigits = 2;
		Assert.Equal("1.25", formatter.Format(1.234));
		Assert.Equal("1.20", formatter.Format(1.224));
		Assert.Equal("10", new DecimalFormatter(new[] { "en-US" }, "US")
			{
				NumberRounder = new IncrementNumberRounder { Increment = 10, RoundingAlgorithm = RoundingAlgorithm.RoundDown },
			}.Format(19));
		formatter.NumberRounder = null!;
		Assert.Equal("1.234", formatter.Format(1.234));
	}

	[Fact]
	public void RoundingAlgorithm_has_the_values_of_the_real_enum()
	{
		Assert.Equal(Enumerable.Range(0, 11), Enum.GetValues(typeof(RoundingAlgorithm)).Cast<int>().OrderBy(i => i));
		Assert.Equal(9, (int)RoundingAlgorithm.RoundHalfToEven);
	}

	// ---- HtmlFormatHelper ----

	[Fact]
	public void CreateHtmlFormat_writes_offsets_that_point_at_the_fragment()
	{
		var fragment = "<b>h\u00e9llo</b> \u20ac";
		var format = HtmlFormatHelper.CreateHtmlFormat(fragment);
		var bytes = System.Text.Encoding.UTF8.GetBytes(format);
		int Header(string name)
		{
			var line = format.Split(new[] { "\r\n" }, StringSplitOptions.None).First(l => l.StartsWith(name + ":"));
			Assert.Equal(10, line.Length - name.Length - 1);
			return int.Parse(line.Substring(name.Length + 1));
		}
		Assert.StartsWith("Version:1.0\r\n", format);
		Assert.Equal(bytes.Length, Header("EndHTML"));
		Assert.Equal(fragment, System.Text.Encoding.UTF8.GetString(bytes, Header("StartFragment"), Header("EndFragment") - Header("StartFragment")));
		Assert.StartsWith("<html>", System.Text.Encoding.UTF8.GetString(bytes, Header("StartHTML"), 6));
		Assert.Contains("<!--StartFragment-->" + fragment + "<!--EndFragment-->", format);
	}

	[Theory]
	[InlineData("")]
	[InlineData("<p>plain</p>")]
	[InlineData("caf\u00e9 \U0001F600 <i>x</i>")]
	public void GetStaticFragment_returns_what_CreateHtmlFormat_wrapped(string fragment) =>
		Assert.Equal(fragment, HtmlFormatHelper.GetStaticFragment(HtmlFormatHelper.CreateHtmlFormat(fragment)));

	[Fact]
	public void GetStaticFragment_falls_back_to_the_comments_and_rejects_other_text()
	{
		Assert.Equal("x", HtmlFormatHelper.GetStaticFragment("<html><body><!--StartFragment-->x<!--EndFragment--></body></html>"));
		Assert.Throws<ArgumentException>(() => HtmlFormatHelper.GetStaticFragment("<p>no markers</p>"));
		Assert.Throws<ArgumentNullException>(() => HtmlFormatHelper.GetStaticFragment(null!));
		Assert.Throws<ArgumentNullException>(() => HtmlFormatHelper.CreateHtmlFormat(null!));
	}

	// ---- Geopoint ----

	[Fact]
	public void A_Geopoint_keeps_its_position_and_describes_itself()
	{
		var position = new BasicGeoposition { Latitude = 47.6, Longitude = -122.3, Altitude = 12 };
		var point = new Geopoint(position);
		Assert.Equal(47.6, point.Position.Latitude);
		Assert.Equal(-122.3, point.Position.Longitude);
		Assert.Equal(12, point.Position.Altitude);
		Assert.Equal(GeoshapeType.Geopoint, point.GeoshapeType);
		Assert.Equal(4326u, point.SpatialReferenceId);
		Assert.Equal(AltitudeReferenceSystem.Geoid, point.AltitudeReferenceSystem);
		var terrain = new Geopoint(position, AltitudeReferenceSystem.Terrain, 3857);
		Assert.Equal(AltitudeReferenceSystem.Terrain, terrain.AltitudeReferenceSystem);
		Assert.Equal(3857u, terrain.SpatialReferenceId);
		Assert.Equal(AltitudeReferenceSystem.Surface, new Geopoint(position, AltitudeReferenceSystem.Surface).AltitudeReferenceSystem);
		Assert.IsAssignableFrom<IGeoshape>(point);
		var viaCtor = new BasicGeoposition(1, 2, 3);
		Assert.Equal((1.0, 2.0, 3.0), (viaCtor.Latitude, viaCtor.Longitude, viaCtor.Altitude));
	}

	[Theory]
	[InlineData(90.1, 0)]
	[InlineData(-90.1, 0)]
	[InlineData(0, 180.1)]
	[InlineData(0, -180.1)]
	[InlineData(double.NaN, 0)]
	[InlineData(0, double.NaN)]
	public void A_position_off_the_globe_is_rejected(double latitude, double longitude) =>
		Assert.Throws<ArgumentException>(() => new Geopoint(new BasicGeoposition(latitude, longitude, 0)));

	[Fact]
	public void The_edges_of_the_globe_are_valid()
	{
		Assert.Equal(90.0, new Geopoint(new BasicGeoposition(90, 180, 0)).Position.Latitude);
		Assert.Equal(-180.0, new Geopoint(new BasicGeoposition(-90, -180, 0)).Position.Longitude);
		Assert.Throws<ArgumentOutOfRangeException>(
			() => new Geopoint(new BasicGeoposition(0, 0, 0), (AltitudeReferenceSystem)9));
	}

	// ---- Contact ----

	[Fact]
	public void A_Contact_composes_its_names()
	{
		var contact = new Contact();
		Assert.Equal(string.Empty, contact.DisplayName);
		Assert.False(contact.IsMe);
		contact.FirstName = "Ada";
		Assert.Equal("Ada", contact.FullName);
		contact.LastName = "Lovelace";
		contact.MiddleName = "King";
		contact.HonorificNamePrefix = "Countess";
		contact.HonorificNameSuffix = "FRS";
		Assert.Equal("Countess Ada King Lovelace FRS", contact.FullName);
		Assert.Equal("Countess Ada King Lovelace FRS", contact.DisplayName);
		Assert.Equal("Lovelace Ada", contact.SortName);
		contact.DisplayNameOverride = "Ada L.";
		Assert.Equal("Ada L.", contact.DisplayName);
		contact.FirstName = null!;
		Assert.Equal(string.Empty, contact.FirstName);
	}

	[Fact]
	public void A_Contact_with_only_a_Name_shows_it_and_sorts_by_what_it_has()
	{
		var contact = new Contact { Name = "Team Inbox" };
		Assert.Equal("Team Inbox", contact.DisplayName);
		Assert.Equal("Team Inbox", contact.SortName);
		contact.LastName = "Smith";
		Assert.Equal("Smith", contact.SortName);
		Assert.Equal("Smith", contact.DisplayName);
	}

	// ---- CastExtensions ----

	[Fact]
	public void As_casts_to_an_implemented_type_and_rejects_others()
	{
		object value = new Contact { Name = "x" };
		Assert.Same(value, value.As<Contact>());
		Assert.Same(value, value.As<object>());
		Assert.Throws<InvalidCastException>(() => value.As<IDisposable>());
		Assert.Null(((object)null!).As<Contact>());
		Assert.Equal(3, ((object)3).As<IComparable>().CompareTo(2) + 2);
	}
}
