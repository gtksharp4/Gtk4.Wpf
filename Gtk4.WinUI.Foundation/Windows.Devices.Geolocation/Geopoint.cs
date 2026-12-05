using System;

namespace Windows.Devices.Geolocation;

/// <summary>The kind of a geographic shape.</summary>
public enum GeoshapeType
{
	Geopoint = 0,
	Geocircle = 1,
	Geopath = 2,
	GeoboundingBox = 3,
}

/// <summary>What the altitude of a position is measured from.</summary>
public enum AltitudeReferenceSystem
{
	Unspecified = 0,
	Terrain = 1,
	Ellipsoid = 2,
	Geoid = 3,
	Surface = 4,
}

/// <summary>A position: latitude and longitude in degrees, altitude in metres.</summary>
public struct BasicGeoposition
{
	public double Latitude;

	public double Longitude;

	public double Altitude;

	public BasicGeoposition(double _Latitude, double _Longitude, double _Altitude)
	{
		Latitude = _Latitude;
		Longitude = _Longitude;
		Altitude = _Altitude;
	}
}

public interface IGeoshape
{
	AltitudeReferenceSystem AltitudeReferenceSystem { get; }

	GeoshapeType GeoshapeType { get; }

	uint SpatialReferenceId { get; }
}

/// <summary>
/// A point on the earth. The latitude must be from -90 to 90 and the longitude from -180 to 180 (anything else, and
/// NaN, throws <see cref="ArgumentException"/>). Without them the layer's defaults, which the metadata does not state,
/// are the Geoid altitude reference and the WGS 84 spatial reference (4326).
/// </summary>
public sealed class Geopoint : IGeoshape
{
	const uint Wgs84 = 4326;

	public Geopoint(BasicGeoposition position)
		: this(position, AltitudeReferenceSystem.Geoid, Wgs84)
	{
	}

	public Geopoint(BasicGeoposition position, AltitudeReferenceSystem altitudeReferenceSystem)
		: this(position, altitudeReferenceSystem, Wgs84)
	{
	}

	public Geopoint(BasicGeoposition position, AltitudeReferenceSystem altitudeReferenceSystem, uint spatialReferenceId)
	{
		if (!(position.Latitude >= -90 && position.Latitude <= 90))
			throw new ArgumentException("The latitude must be from -90 to 90 degrees.", nameof(position));
		if (!(position.Longitude >= -180 && position.Longitude <= 180))
			throw new ArgumentException("The longitude must be from -180 to 180 degrees.", nameof(position));
		if (altitudeReferenceSystem < AltitudeReferenceSystem.Unspecified || altitudeReferenceSystem > AltitudeReferenceSystem.Surface)
			throw new ArgumentOutOfRangeException(nameof(altitudeReferenceSystem));
		Position = position;
		AltitudeReferenceSystem = altitudeReferenceSystem;
		SpatialReferenceId = spatialReferenceId;
	}

	public AltitudeReferenceSystem AltitudeReferenceSystem { get; }

	public GeoshapeType GeoshapeType => GeoshapeType.Geopoint;

	public BasicGeoposition Position { get; }

	public uint SpatialReferenceId { get; }
}
