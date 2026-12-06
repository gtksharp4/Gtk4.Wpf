using System;
using System.Collections.Generic;
using System.Numerics;
using Windows.Foundation;
using Microsoft.Graphics.DirectX;

namespace Microsoft.UI.Composition.Scenes;

/// <summary>
/// The axis-aligned box around the vertices of a <see cref="SceneMesh"/>, a snapshot taken when
/// <see cref="SceneMesh.Bounds"/> is read.
/// </summary>
public sealed class SceneBoundingBox : SceneObject
{
	internal SceneBoundingBox(Compositor compositor, Vector3 min, Vector3 max) : base(compositor)
	{
		Min = min;
		Max = max;
	}

	public Vector3 Min { get; }

	public Vector3 Max { get; }

	public Vector3 Center => (Min + Max) / 2;

	/// <summary>Half the <see cref="Size"/>.</summary>
	public Vector3 Extents => (Max - Min) / 2;

	public Vector3 Size => Max - Min;
}

/// <summary>
/// The geometry of a scene: attribute streams (positions, normals, colors, texture coordinates, indices) copied from
/// memory buffers. The rasterizer draws <see cref="DirectXPrimitiveTopology.TriangleList"/> and
/// <see cref="DirectXPrimitiveTopology.TriangleStrip"/>; points and lines are stored and not drawn, and so is a mesh
/// whose topology is <see cref="DirectXPrimitiveTopology.Undefined"/> (the default). Accepted formats: Vertex and
/// Normal as R32G32B32Float or R32G32B32A32Float; TexCoord0 and TexCoord1 as R32G32Float; Color as
/// R32G32B32A32Float, R32G32B32Float or R8G8B8A8UIntNormalized; Index as R16UInt or R32UInt. An attribute in another
/// format is stored and ignored.
/// </summary>
public sealed class SceneMesh : SceneObject
{
	readonly Dictionary<SceneAttributeSemantic, (DirectXPixelFormat Format, byte[] Data)> _attributes =
		new Dictionary<SceneAttributeSemantic, (DirectXPixelFormat, byte[])>();

	SceneMesh(Compositor compositor) : base(compositor)
	{
		Define("PrimitiveTopology", DirectXPrimitiveTopology.Undefined);
	}

	public static SceneMesh Create(Compositor compositor) =>
		new SceneMesh(compositor ?? throw new ArgumentNullException(nameof(compositor)));

	public DirectXPrimitiveTopology PrimitiveTopology
	{
		get => Get<DirectXPrimitiveTopology>("PrimitiveTopology");
		set => Set("PrimitiveTopology", value);
	}

	/// <summary>The box around the vertices; empty (all zero) while the mesh has no readable Vertex attribute.</summary>
	public SceneBoundingBox Bounds
	{
		get
		{
			var vertices = MeshData.ReadVec3(this, SceneAttributeSemantic.Vertex);
			if (vertices == null || vertices.Length == 0)
				return new SceneBoundingBox(Compositor, Vector3.Zero, Vector3.Zero);
			var min = vertices[0];
			var max = vertices[0];
			foreach (var v in vertices)
			{
				min = Vector3.Min(min, v);
				max = Vector3.Max(max, v);
			}
			return new SceneBoundingBox(Compositor, min, max);
		}
	}

	/// <summary>
	/// Copies the memory of <paramref name="memory"/> as the attribute stream <paramref name="semantic"/> in
	/// <paramref name="format"/>; a later call for the same semantic replaces the stream.
	/// </summary>
	public void FillMeshAttribute(SceneAttributeSemantic semantic, DirectXPixelFormat format, MemoryBuffer memory)
	{
		if (memory == null)
			throw new ArgumentNullException(nameof(memory));
		using var reference = memory.CreateReference();
		_attributes[semantic] = (format, (byte[])MemoryBuffer.GetBytes(reference).Clone());
		Invalidate();
	}

	internal bool TryGetAttribute(SceneAttributeSemantic semantic, out DirectXPixelFormat format, out byte[] data)
	{
		if (_attributes.TryGetValue(semantic, out var entry))
		{
			format = entry.Format;
			data = entry.Data;
			return true;
		}
		format = DirectXPixelFormat.Unknown;
		data = Array.Empty<byte>();
		return false;
	}
}

/// <summary>Reads the attribute streams of a mesh into arrays.</summary>
static class MeshData
{
	public static Vector3[]? ReadVec3(SceneMesh mesh, SceneAttributeSemantic semantic)
	{
		if (!mesh.TryGetAttribute(semantic, out var format, out var data))
			return null;
		int stride = format == DirectXPixelFormat.R32G32B32Float ? 12
			: format == DirectXPixelFormat.R32G32B32A32Float ? 16 : 0;
		if (stride == 0)
			return null;
		var result = new Vector3[data.Length / stride];
		for (int i = 0; i < result.Length; i++)
			result[i] = new Vector3(BitConverter.ToSingle(data, i * stride), BitConverter.ToSingle(data, i * stride + 4),
				BitConverter.ToSingle(data, i * stride + 8));
		return result;
	}

	public static Vector2[]? ReadVec2(SceneMesh mesh, SceneAttributeSemantic semantic)
	{
		if (!mesh.TryGetAttribute(semantic, out var format, out var data) || format != DirectXPixelFormat.R32G32Float)
			return null;
		var result = new Vector2[data.Length / 8];
		for (int i = 0; i < result.Length; i++)
			result[i] = new Vector2(BitConverter.ToSingle(data, i * 8), BitConverter.ToSingle(data, i * 8 + 4));
		return result;
	}

	public static Vector4[]? ReadColors(SceneMesh mesh)
	{
		if (!mesh.TryGetAttribute(SceneAttributeSemantic.Color, out var format, out var data))
			return null;
		switch (format)
		{
			case DirectXPixelFormat.R32G32B32A32Float:
			{
				var result = new Vector4[data.Length / 16];
				for (int i = 0; i < result.Length; i++)
					result[i] = new Vector4(BitConverter.ToSingle(data, i * 16), BitConverter.ToSingle(data, i * 16 + 4),
						BitConverter.ToSingle(data, i * 16 + 8), BitConverter.ToSingle(data, i * 16 + 12));
				return result;
			}
			case DirectXPixelFormat.R32G32B32Float:
			{
				var result = new Vector4[data.Length / 12];
				for (int i = 0; i < result.Length; i++)
					result[i] = new Vector4(BitConverter.ToSingle(data, i * 12), BitConverter.ToSingle(data, i * 12 + 4),
						BitConverter.ToSingle(data, i * 12 + 8), 1f);
				return result;
			}
			case DirectXPixelFormat.R8G8B8A8UIntNormalized:
			{
				var result = new Vector4[data.Length / 4];
				for (int i = 0; i < result.Length; i++)
					result[i] = new Vector4(data[i * 4], data[i * 4 + 1], data[i * 4 + 2], data[i * 4 + 3]) / 255f;
				return result;
			}
			default:
				return null;
		}
	}

	/// <summary>The index stream, or null when the mesh has none (the vertices are then taken in order).</summary>
	public static int[]? ReadIndices(SceneMesh mesh)
	{
		if (!mesh.TryGetAttribute(SceneAttributeSemantic.Index, out var format, out var data))
			return null;
		if (format == DirectXPixelFormat.R16UInt)
		{
			var result = new int[data.Length / 2];
			for (int i = 0; i < result.Length; i++)
				result[i] = BitConverter.ToUInt16(data, i * 2);
			return result;
		}
		if (format == DirectXPixelFormat.R32UInt)
		{
			var result = new int[data.Length / 4];
			for (int i = 0; i < result.Length; i++)
				result[i] = (int)Math.Min(BitConverter.ToUInt32(data, i * 4), int.MaxValue);
			return result;
		}
		return null;
	}
}
